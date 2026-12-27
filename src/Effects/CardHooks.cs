using Entelechia.Cards;
using Entelechia.Powers;
using Entelechia.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace EntelechiaFX;

/// <summary>技能牌和能力牌：借战斗记录的三个时刻起演——开始结算、获得格挡、结算完。只看，不改。</summary>
[HarmonyPatch(typeof(CombatHistory))]
internal static class OnCard
{
    private static readonly Dictionary<CardModel, int> Blocks = [];

    [HarmonyPrefix, HarmonyPatch(nameof(CombatHistory.CardPlayStarted))]
    private static void Started(CardPlay cardPlay)
    {
        if (cardPlay.Card is not EntCard card) return;
        Main.Safe("Card." + card.GetType().Name, () =>
        {
            Stage.Tick(); // 动效可能是战斗中途才打开的
            Blocks.Remove(card); if (Stage.Room == null || Cast.Of(card, cardPlay.Target) is not { } c) return;
            if ((Skills.Start.GetValueOrDefault(card.GetType()) ?? PowerCards.Start.GetValueOrDefault(card.GetType()) ?? Partners.Start.GetValueOrDefault(card.GetType())) is { } play) play(c);
        });
    }

    [HarmonyPrefix, HarmonyPatch(nameof(CombatHistory.BlockGained))]
    private static void Blocked(int amount, CardPlay? cardPlay)
    {
        if (amount <= 0 || cardPlay?.Card is not EntCard card || !Skills.Block.TryGetValue(card.GetType(), out var play)) return;
        Main.Safe("Block." + card.GetType().Name, () => { var n = Blocks.GetValueOrDefault(card); Blocks[card] = n + 1; if (Cast.Of(card, cardPlay.Target) is { } c) play(c, n); });
    }

    [HarmonyPrefix, HarmonyPatch(nameof(CombatHistory.CardPlayFinished))]
    private static void Finished(CardPlay cardPlay)
    {
        if (cardPlay.Card is not EntCard card) return;
        Skills.Playing.Remove(card); Blocks.Remove(card);
        Main.Safe("End." + card.GetType().Name, () => { if (Skills.End.TryGetValue(card.GetType(), out var play) && Cast.Of(card, cardPlay.Target) is { } c) play(c); });
    }
}

/// <summary>联机牌：一头是她，一头是队友。</summary>
internal static class Partners
{
    public static readonly Dictionary<Type, Action<Cast>> Start = new()
    {
        // 输血：血袋挂起来，管子连到队友
        [typeof(Transfusion)] = c =>
        {
            if (Stage.Of(c.Target) is not { } n) return; var to = Stage.Chest(n) - c.Feet;
            c.Do(0, 0, 1.15f, (a, p) =>
            {
                var o = a.Open; float bx = to.X * .5f, by = Math.Min(-330, to.Y - 190); var tube = p.Bend(bx, by + 118, bx + (to.X - bx) * .25f, to.Y + 70, to.X, to.Y, 36); var m = (int)(tube.Count * Ease.Out(a.U(.06f, .3f)) * (1 - a.Close)); if (m > 2) { p.L(Pal.Rose, 4, tube.Take(m).ToList()); for (var i = 0; i < 5; i++) { var u = Mathf.PosMod(a.Age * 1.7f + i * .2f, 1) * (m - 1); p.K.Oval(tube[(int)u], 7, 7, Pal.Ink, 2); p.K.Oval(tube[(int)u], 7, 7, Pal.Blood); } }
                var feed = p.Bend(20, -160, bx * .3f, by - 60, bx, by, 24); var f = (int)(feed.Count * Ease.Out(a.Age / .16f) * (1 - a.Close)); if (f > 2) p.L(Pal.Blood, 3.4f, feed.Take(f).ToList()); Props.Bag(p.At(bx, by, 0, o), .95f - .6f * a.U(.2f, 1), a.Age);
                Props.Heart(p.At(to.X, to.Y - 130, 0, .46f * a.Late(.4f)), 1, a.Age);
            });
        },
        // 共舞：两个人脚下各转起一圈缎带
        [typeof(DanceTogether)] = c =>
        {
            c.Do(8, -84, 1.1f, (a, p) => { Skills.Swirl(a, p, 150, 34, 10, 9); PowerCards.Notes(a, p, -260); });
            if (Stage.Of(c.Target) is { } n) Stage.Play(new Act { At = Stage.Feet(n) + new Vector2(0, -84), Life = 1.1f, Draw = (a, p) => { Skills.Swirl(a, p, 150, 34, 10, -9); PowerCards.Notes(a, p, -260); } });
        },
        // 分你一支烛：烛飞到每个人手里
        [typeof(CandleForYou)] = c =>
        {
            foreach (var p in c.Card.CombatState?.Players ?? []) if (p != c.Owner && Stage.Of(p.Creature) is { } n) Stage.Play(new ThrownCandle { From = c.Chest, To = Stage.Chest(n), Time = .34f });
            c.Do(96, -120, .8f, (a, p) => { foreach (var s in (float[])[-1, 1]) Props.Candle(p.At(s * 17, 0, s * .16f, 1.5f * a.Pop), a.Age * 11 + s, 1); p.Star(0, -146, 34 * MathF.Sin(MathF.PI * a.U(.15f, .7f)), Pal.Cream, a.Age); }, false, (0, a => a.Halo(0, -80, 420, Pal.Gold with { A = .6f }))); Sound.Play("throw", .5f);
        },
        // 殿下的愿景：王冠落在每个人头上
        [typeof(HighnessVision)] = c =>
        {
            foreach (var p in c.Card.CombatState?.Players ?? []) if (p.Creature.IsAlive && Stage.Of(p.Creature) is { } n)
                Stage.Play(new Act { At = Stage.Feet(n) + new Vector2(24, -Math.Max(300, Stage.Size(n).Y + 20)), Life = 1.1f, Draw = (a, q) => { var u = Ease.Out(a.Age / .22f); Props.Crown(q.At(0, -90 * (1 - u), .05f * MathF.Sin(a.Age * 7), 1.05f * a.Pop)); var s = MathF.Sin(MathF.PI * a.U(.2f, .7f)); q.Star(-88, -70, 28 * s, Pal.Bone, a.Age); q.Star(92, -50, 22 * s, Pal.Gold, a.Age); } });
        },
    };
}

/// <summary>每回合开始时的机械足：探出来护一下。六足形态里足本来就在外面。</summary>
[HarmonyPatch(typeof(MechanicalLegsPower), nameof(MechanicalLegsPower.AfterPlayerTurnStart))]
internal static class OnBrace
{
    private static void Prefix(MechanicalLegsPower __instance, Player player) { if (player == __instance.Owner.Player) Main.Safe("Brace", () => Aura.Ensure(player)?.Brace(.6f)); }
}

/// <summary>越舞越深：攒够了，花瓣转一圈。</summary>
[HarmonyPatch(typeof(DeeperTheDancePower), nameof(DeeperTheDancePower.AfterDamageGiven))]
internal static class OnDance
{
    private static void Prefix(DeeperTheDancePower __instance, out decimal __state) => __state = __instance.DynamicVars["Left"].BaseValue;
    private static void Postfix(DeeperTheDancePower __instance, decimal __state)
    {
        if (__instance.DynamicVars["Left"].BaseValue <= __state) return; // 剩余次数跳回去，说明刚攒满
        Main.Safe("Dance", () => { if (Stage.Of(__instance.Owner) is { } n) Stage.Play(new Act { At = Stage.Feet(n) + new Vector2(8, -84), Life = .75f, Draw = (a, p) => Skills.Swirl(a, p, 160, 36, 9, 9) }); });
    }
}

/// <summary>没有自带特效的群体伤害：血镰附身、残缺的雇佣合同。</summary>
[HarmonyPatch]
internal static class OnGhost
{
    private static readonly AsyncLocal<string?> Now = new();

    private static IEnumerable<System.Reflection.MethodBase> TargetMethods() => [AccessTools.Method(typeof(HauntingScythePower), nameof(HauntingScythePower.BeforeSideTurnEnd)), AccessTools.Method(typeof(TornContract), nameof(TornContract.AfterDamageGiven))];
    private static void Prefix(object __instance, out string? __state) { __state = Now.Value; Now.Value = __instance is TornContract ? "contract" : "scythe"; }
    private static void Postfix(string? __state) => Now.Value = __state;

    internal static void Hit(IEnumerable<Creature> targets, Creature? dealer, CardModel? card)
    {
        if (Now.Value is not { } what || card != null || dealer == null) return; Now.Value = null;
        Main.Safe("Ghost", () =>
        {
            var foes = targets.Select(Stage.Of).OfType<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>().ToList(); if (foes.Count == 0) return;
            if (what == "scythe") { if (Stage.Of(dealer) is { } me) PowerCards.Haunt(Stage.Feet(me), .8f); Sound.Play("slash", .8f); }
            foreach (var n in foes)
            {
                Stage.Play(new Cut { At = Stage.Chest(n), Floor = Stage.Feet(n).Y, Angle = what == "scythe" ? -.3f : -1f, Power = what == "scythe" ? 1.3f : .8f, PetalCount = 1 });
                if (what == "contract") Stage.Play(new Act { At = Stage.Chest(n) - new Vector2(0, 40), Life = .5f, In = .08f, Draw = (a, p) => { var u = Ease.Out(a.U(.08f, .4f)); foreach (var s in (float[])[-1, 1]) p.At(s * (26 + 46 * u), 40 * u * u, s * .5f * u, a.Pop, s < 0).F(Pal.Bone, -24, -44, 24, -44, 18, -20, 26, 2, 16, 22, 24, 44, -24, 44); } });
            }
        });
    }
}

[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage), typeof(PlayerChoiceContext), typeof(IEnumerable<Creature>), typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel), typeof(CardPlay))]
internal static class OnGhostDamage
{
    private static void Prefix(IEnumerable<Creature>? targets, Creature? dealer, CardModel? cardSource) { if (targets != null) OnGhost.Hit(targets, dealer, cardSource); }
}
