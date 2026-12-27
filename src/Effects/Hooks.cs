using Entelechia.Cards;
using Entelechia.Core;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.ValueProps;

namespace EntelechiaFX;

/// <summary>一次攻击的演出。用 AttackCommand 自带的特效插槽接进去，伤害怎么算、打几下都不碰。</summary>
internal class Strike(AttackCommand cmd, EntCard card)
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AttackCommand, Strike> Running = [];
    public static Strike? Of(AttackCommand cmd) => Running.TryGetValue(cmd, out var s) ? s : null;

    protected readonly AttackCommand Cmd = cmd;
    protected readonly EntCard Card = card;
    protected int Index = -1;
    /// <summary>总共打几下，执行开始时由游戏算出（含血镰回旋等加成）。</summary>
    public int Total = 1;
    protected bool IsLast => Index >= Total - 1;
    protected float Power { get; } = Math.Clamp((card.DynamicVars.ContainsKey("Damage") ? (float)card.DynamicVars.Damage.BaseValue : 8) / 9f, .75f, 1.9f);
    /// <summary>刀口的方向。</summary>
    protected float Angle;
    private bool _landed;

    /// <summary>最近一次打中的敌人胸口位置（屏幕坐标），收血的血线从这里抽出来。</summary>
    public static readonly Dictionary<Player, Vector2> Wound = [];

    public static void Attach(AttackCommand cmd)
    {
        if (cmd.ModelSource is not EntCard card || Stage.Room == null || Running.TryGetValue(cmd, out _)) return;
        // 不用斩击特效的攻击，除非专门做了动效，否则保持原样
        if (card is not (SixLeggedTrample or LittlePomegranate) && cmd.HitVfx is not ("vfx/vfx_attack_slash" or "vfx/vfx_giant_horizontal_slash")) return;
        Strike s = card switch
        {
            Candle c => new CandleStrike(cmd, c), CrimsonConvergence => new ConvergenceStrike(cmd, card), SixLeggedTrample => new TrampleStrike(cmd, card), BladeAtThroat => new ThroatStrike(cmd, card),
            RiverOfBlood => new FloodStrike(cmd, card), LastLetter => new LetterStrike(cmd, card), UninvitedGuest => new GuestStrike(cmd, card), Extract => new ExtractStrike(cmd, card),
            RoseShadow => new RoseShadowStrike(cmd, card), SweepAway => new SweepStrike(cmd, card), PassingGlance => new GlanceStrike(cmd, card), CandleSnips => new SnipStrike(cmd, card),
            BloodThread => new ThreadStrike(cmd, card), HeavyScythe => new HeavyStrike(cmd, card), DrawBlood => new RedStrike(cmd, card), LittlePomegranate => new BatStrike(cmd, card),
            CrossedScythes => new CrossStrike(cmd, card), Twirl => new TwirlStrike(cmd, card), FallingScythe => new FallStrike(cmd, card), BorrowedFlame => new FlameStrike(cmd, card),
            NotADropSpilled => new NoDropStrike(cmd, card), BloodPursuit => new PursuitStrike(cmd, card), CeilingAmbush => new CeilingStrike(cmd, card), GentleInterrogation => new LampStrike(cmd, card),
            Wither => new WitherStrike(cmd, card), ScatteredPetals => new BuryStrike(cmd, card), SeverTies => new SeverStrike(cmd, card), FerryAcross => new FerryStrike(cmd, card),
            LongWait => new WaitStrike(cmd, card), RiverFerriesYou => new RiverStrike(cmd, card), _ => new Strike(cmd, card),
        };
        Running.Add(cmd, s);
        cmd.WithHitFx(null, cmd.HitSfx, cmd.TmpHitSfx);
        cmd.WithAttackerFx(() => { Main.Safe("Strike.Wind", () => { s.Index++; s._landed = false; s.Wind(); }); return null; });
        cmd.WithHitVfxNode(c => { Main.Safe("Strike.Land", () => { s.Land(c); s.Step(c); }); return null; });
        s.Prepare();
    }

    protected virtual void Prepare() { }

    protected List<Creature> Foes => Card.CardPlayTarget(Cmd) is { } one ? [one] : Card.CombatState?.HittableEnemies.ToList() ?? [];

    protected MegaCrit.Sts2.Core.Nodes.Combat.NCreature? Foe => Foes.Select(Stage.Of).FirstOrDefault(n => n != null);
    protected MegaCrit.Sts2.Core.Nodes.Combat.NCreature? Me => Stage.Of(Card.Owner.Creature);

    /// <summary>步步生花：每打中一下，敌人脚边开一朵。</summary>
    private void Step(Creature c)
    {
        if (!Card.Owner.Creature.HasPower<global::Entelechia.Powers.StepsInBloomPower>() || Stage.Of(c) is not { } n) return; var i = Index;
        Stage.Play(new Act { At = Stage.Feet(n) + new Vector2((i % 5 - 2) * 34, -16 - i % 2 * 12), Life = .62f, Draw = (a, p) => p.Rose(0, 0, 23 * a.Pop, i, i + 2 * Ease.Out(a.Age / .4f)) });
    }

    /// <summary>敌阵的中心、脚底、半宽（屏幕坐标）。</summary>
    protected (Vector2 Center, float Floor, float Half)? Group()
    {
        var nodes = Foes.Select(Stage.Of).OfType<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>().ToList();
        if (nodes.Count == 0) return null;
        float left = nodes.Min(n => Stage.Chest(n).X - Stage.Size(n).X / 2), right = nodes.Max(n => Stage.Chest(n).X + Stage.Size(n).X / 2);
        return (new((left + right) / 2, nodes.Average(n => Stage.Chest(n).Y)), nodes.Max(n => Stage.Feet(n).Y), (right - left) / 2);
    }

    /// <summary>挥击动作开始。弧光掐着时间走，命中时刀尖正好经过敌人。</summary>
    protected virtual void Wind()
    {
        if (Group() is not { } g) return;
        var lead = Stage.Lead; const float sweep = .13f; var delay = Math.Max(0, lead - sweep * .5f); var mirror = Index % 2 == 1;
        if (Foes.Count > 1 || Card.TargetType == TargetType.AllEnemies)
        {
            var r = Math.Clamp(g.Half * 1.25f, 230, 620); Angle = mirror ? MathF.PI : 0;
            Stage.Play(new Slash { Center = g.Center + new Vector2(0, -r * .30f), Radius = r, Tilt = MathF.PI + (mirror ? .12f : -.12f), Mirror = !mirror, Flat = .42f, Span = 1.75f, Width = .27f, Delay = delay, Sweep = sweep + .02f, Line = 5, Cue = "slash" });
        }
        else
        {
            // 刀背着她往外弯；每一下换个角度，免得多段攻击看着像同一刀
            var bulge = mirror ? .42f : -.30f; bulge += Index % 4 >= 2 ? (mirror ? -.75f : .65f) : 0; bulge += Stage.R(-.1f, .1f);
            var r = 200 * MathF.Sqrt(Power); const float flat = .95f; Angle = bulge + (mirror ? -1 : 1) * MathF.PI / 2;
            Stage.Play(new Slash { Center = g.Center + new Vector2(0, -26) - Stage.Dir(bulge) * r * flat * .84f, Radius = r, Tilt = bulge + MathF.PI / 2, Mirror = mirror, Flat = flat, Span = 1.5f, Width = .37f, Delay = delay, Sweep = sweep, Cue = "slash" });
        }
    }

    protected virtual void Land(Creature c)
    {
        if (Stage.Of(c) is not { } n) return;
        Mark(c);
        Stage.Play(new Cut { At = Stage.Chest(n), Floor = Stage.Feet(n).Y, Angle = Angle, Power = Power, PetalCount = Total > 3 ? 1 : 2 });
    }

    protected void Mark(Creature c)
    {
        if (_landed || Stage.Of(c) is not { } n) return;
        _landed = true; Wound[Card.Owner] = Stage.Chest(n);
    }

    public virtual void Finish() { }

    /// <summary>这次攻击结算途中，停顿放慢或压紧的倍数。只影响等待，不影响结算。</summary>
    public virtual float Pace => 1;
    /// <summary>当前异步流程里正在结算的攻击。</summary>
    internal static readonly AsyncLocal<Strike?> Current = new();
}

internal static class CardTargets
{
    /// <summary>单体攻击的目标；群攻为空。</summary>
    public static Creature? CardPlayTarget(this CardModel card, AttackCommand cmd) => cmd.IsSingleTargeted ? cmd.CardPlay?.Target : null;
}

/// <summary>打出心烛。</summary>
internal sealed class CandleStrike(AttackCommand cmd, Candle card) : Strike(cmd, card)
{
    protected override void Wind()
    {
        if (Group() is not { } g) return;
        var me = Stage.Of(Card.Owner.Creature);
        var from = Index == 0 ? Aura.Of(Card.Owner.Creature)?.Throw((Candle)Card) ?? Recalled.Take() : null;
        if ((from ?? (me == null ? null : Stage.Chest(me))) is { } a) Stage.Play(new ThrownCandle { From = a, To = g.Center, Time = Math.Max(.05f, Stage.Lead) });
        Sound.Play("throw", .7f);
    }

    protected override void Land(Creature c)
    {
        if (Stage.Of(c) is not { } n) return;
        Mark(c);
        Stage.Play(new Fire { At = Stage.Feet(n), Width = Stage.Size(n).X, Tall = Stage.Size(n).Y, Size = 1.15f });
        Sound.Play("burn");
    }
}

/// <summary>绯红壁合。</summary>
internal sealed class ConvergenceStrike(AttackCommand cmd, EntCard card) : Strike(cmd, card)
{
    private Convergence? _fx;
    private float _slow;

    // 第一下之前等镰刃凝成，最后一下之前停一拍。只是演出上的等待，快速模式更短，即时模式不等
    protected override void Prepare() => Cmd.AfterAttackerAnim(async () =>
    {
        if (Index == 0) await MegaCrit.Sts2.Core.Commands.Cmd.CustomScaledWait(.2f, .45f);
        else if (IsLast) await MegaCrit.Sts2.Core.Commands.Cmd.CustomScaledWait(.12f, .28f);
    });

    protected override void Wind()
    {
        if (Group() is not { } g) return;
        _fx ??= Stage.Play(new Convergence { Center = g.Center + new Vector2(0, -20), Floor = g.Floor, Reach = Math.Clamp(g.Half * 1.1f, 250, 520) });
        _slow = Stage.Lead switch { < .05f => 0, < .15f => Index == 0 ? .2f : IsLast ? .12f : 0, _ => Index == 0 ? .45f : IsLast ? .28f : 0 };
        _fx?.Swing(Index, IsLast, Stage.Lead + _slow);
    }

    private int _struck = -1;
    protected override void Land(Creature c)
    {
        if (Stage.Of(c) is not { } n) return;
        Mark(c);
        Stage.Play(new Cut { At = Stage.Chest(n), Floor = Stage.Feet(n).Y, Angle = IsLast ? -MathF.PI / 2 : Index % 2 == 0 ? .2f : MathF.PI - .2f, Power = IsLast ? 1.7f : 1, PetalCount = IsLast ? 0 : 3 });
        if (_struck == Index) return;
        _struck = Index;
        if (!IsLast) return;
        _fx?.Clash();
        NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal);
        NGame.Instance?.DoHitStop(ShakeStrength.Medium, ShakeDuration.Short);
    }

    public override void Finish() => _fx?.End();
}

[HarmonyPatch(typeof(AttackCommand), nameof(AttackCommand.Execute))]
internal static class OnAttack
{
    private static void Prefix(AttackCommand __instance, out Strike? __state)
    {
        __state = Strike.Current.Value;
        Main.Safe("OnAttack", () => Strike.Attach(__instance));
        Strike.Current.Value = Strike.Of(__instance);
    }

    private static void Postfix(AttackCommand __instance, Task __result, Strike? __state)
    {
        Strike.Current.Value = __state;
        if (Strike.Of(__instance) is not { } s) return;
        if (__result.IsCompleted) { Main.Safe("Strike.Finish", s.Finish); return; }
        _ = Wait();
        async Task Wait() { try { await __result; } catch { /* 游戏自己会处理 */ } Main.Safe("Strike.Finish", s.Finish); }
    }
}

/// <summary>拦最底层的等待。上面的 CustomScaledWait 会被游戏自己的代码内联，拦不全。</summary>
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Commands.Cmd), nameof(MegaCrit.Sts2.Core.Commands.Cmd.Wait), typeof(float), typeof(CancellationToken), typeof(bool))]
internal static class OnWait
{
    private static void Prefix(ref float seconds)
    {
        if (Strike.Current.Value is { } s) seconds *= s.Pace;
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyAttackHitCount))]
internal static class OnHitCount
{
    private static void Postfix(AttackCommand attackCommand, decimal __result) { if (Strike.Of(attackCommand) is { } s) s.Total = (int)Math.Ceiling(__result); }
}

/// <summary>流血、收血。</summary>
[HarmonyPatch(typeof(Blood))]
internal static class OnBlood
{
    /// <summary>本体自带的血花由这里的动效代替，只拦紧接着的那一次。</summary>
    internal static Creature? Mute;

    [HarmonyPrefix, HarmonyPatch(nameof(Blood.Bleed))]
    private static void Bleed(Player player, decimal amount)
    {
        if (amount <= 0 || player.PlayerCombatState == null) return;
        Main.Safe("Bleed", () =>
        {
            if (Stage.Of(player.Creature) is not { } n) return;
            Mute = player.Creature;
            Stage.Play(new Bleed { Chest = Stage.Chest(n), Floor = Stage.Feet(n).Y, Amount = (int)amount });
            // 不另外配音：获得血痕时游戏自己会播原版的增益音效
        });
    }

    [HarmonyPostfix, HarmonyPatch(nameof(Blood.Bleed))]
    private static void Bled() => Mute = null;

    [HarmonyPrefix, HarmonyPatch(nameof(Blood.Recover))]
    private static void Recover(Player player, int max)
    {
        var amount = Math.Min(max, Blood.Trace(player));
        if (amount <= 0 || player.Creature.IsDead) return;
        Main.Safe("Recover", () =>
        {
            if (Stage.Of(player.Creature) is not { } n) return;
            Aura.Of(player.Creature)?.Recovering();
            if (!Strike.Wound.Remove(player, out var from)) return; // 不是打出来的（重盈、银链），只收身边的血珠
            Stage.Play(new Siphon { From = from, To = Stage.Chest(n), Amount = amount });
        });
    }
}

/// <summary>心烛燃烧。</summary>
[HarmonyPatch(typeof(Candle), nameof(Candle.Burn))]
internal static class OnBurn
{
    internal sealed class Burning { public Ember? Fx; public Candle Card = null!; }
    internal static readonly AsyncLocal<Burning?> Now = new();

    private static void Prefix(Candle __instance, out Burning? __state)
    {
        __state = Now.Value;
        var b = new Burning { Card = __instance };
        Main.Safe("Burn", () =>
        {
            var me = __instance.Owner.Creature;
            if (Stage.Of(me) is not { } n || __instance.CombatState?.HittableEnemies.Any() != true) return;
            b.Fx = Stage.Play(new Ember { From = Aura.Of(me)?.Flare(__instance) ?? Stage.Chest(n) });
        });
        Now.Value = Stage.Room == null ? null : b; // 不演的时候留着原版的火星
    }

    private static void Postfix(Burning? __state) => Now.Value = __state;
}

/// <summary>烧到谁身上：伤害结算的那一刻火扑过去。</summary>
[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage), typeof(MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext), typeof(IEnumerable<Creature>), typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel), typeof(CardPlay))]
internal static class OnBurnDamage
{
    private static void Prefix(IEnumerable<Creature>? targets, CardModel? cardSource)
    {
        if (OnBurn.Now.Value is not { } b || cardSource != b.Card || targets == null) return;
        var fx = b.Fx; b.Fx = null;
        if (fx == null || fx.Done) return;
        Main.Safe("BurnDamage", () =>
        {
            var at = targets.Select(Stage.Of).OfType<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>().ToList();
            fx.Aim(at.Select(Stage.Chest));
            foreach (var n in at) Stage.Play(new Fire { At = Stage.Feet(n), Width = Stage.Size(n).X, Tall = Stage.Size(n).Y, Size = at.Count > 1 ? .75f : .9f, Delay = .06f });
            Sound.Play("burn");
        });
    }
}

[HarmonyPatch(typeof(VfxCmd), nameof(VfxCmd.PlayOnCreatureCenter))]
internal static class Hush
{
    private static bool Prefix(Creature target, string path)
    {
        if (path == "vfx/vfx_bloody_impact" && OnBlood.Mute == target) { OnBlood.Mute = null; return false; }
        if (path == "vfx/vfx_bloody_impact" && (OnParting.Now.Value != null || OnSever.Now)) return false;
        if (path == "vfx/vfx_attack_slash" && OnLegs.Now.Value is { } me && OnLegs.Stab(me, target)) return false;
        return !(path == "vfx/vfx_attack_blunt" && OnBurn.Now.Value != null);
    }
}
