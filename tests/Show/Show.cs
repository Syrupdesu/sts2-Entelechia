using Entelechia.Cards;
using Entelechia.Character;
using Entelechia.Core;
using Entelechia.Powers;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.AutoSlay;
using MegaCrit.Sts2.Core.AutoSlay.Handlers.Rooms;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace EntelechiaFXShow;

/// <summary>录样片：进第一场战斗，按剧本打牌。日志里的 [FX] 行给后期剪辑和配音用。</summary>
[ModInitializer("Init")]
public static class Show
{
    static string Mode => CommandLineHelper.GetValue("fx-show") ?? "";
    static SceneTree Tree => (SceneTree)Engine.GetMainLoop();
    static int _frame; static bool _started, _ran;
    static void Log(string s) => GD.Print($"[FX] {_frame} {s}");

    public static void Init()
    {
        if (Mode == "") return;
        new Harmony("fx.show").PatchAll(typeof(Show).Assembly);
        EntelechiaFX.Sound.Trace = (n, p, v) => Log($"cue {n} {p:F3} {v:F2}");
    }

    [HarmonyPatch(typeof(NGame), "LaunchMainMenu")]
    static class Launch
    {
        static void Postfix(ref Task __result) => __result = Go(__result);
        static async Task Go(Task t)
        {
            Tree.ProcessFrame += () => _frame++;
            await t;
            if (_started) return; _started = true;
            Engine.TimeScale = 6;
            new AutoSlayer().Start("SEED1");
        }
    }

    [HarmonyPatch(typeof(NCharacterSelectButton), "Select")]
    static class Pick
    {
        static bool Prefix(NCharacterSelectButton __instance)
        {
            if (__instance.Character is TheEntelechia) return true;
            foreach (var n in __instance.GetParent().GetChildren()) if (n is NCharacterSelectButton { Character: TheEntelechia } b) { b.Select(); return false; }
            return true;
        }
    }

    [HarmonyPatch(typeof(CombatRoomHandler), "get_Timeout")]
    static class Patience { static void Postfix(ref TimeSpan __result) => __result = TimeSpan.FromMinutes(30); }

    /// <summary>记下流血和游戏自带的增益音效，好核对次数（录像里没有游戏原声）。</summary>
    [HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.Audio.NAudioManager), "PlayOneShot", typeof(string), typeof(Dictionary<string, float>), typeof(float))]
    static class NativeSfx { static void Prefix(string path) { if (path.EndsWith("/buff")) Log("native " + path); } }

    [HarmonyPatch(typeof(MegaCrit.Sts2.Core.Combat.History.CombatHistory), "CardPlayStarted")]
    static class Began { static void Prefix(CardPlay cardPlay) => Log("start " + cardPlay.Card.GetType().Name); }

    [HarmonyPatch(typeof(Blood), nameof(Blood.Bleed))]
    static class Bled { static void Prefix(decimal amount) => Log($"bled {amount}"); }

    [HarmonyPatch]
    static class LongerWaits
    {
        static IEnumerable<System.Reflection.MethodBase> TargetMethods() => typeof(MegaCrit.Sts2.Core.AutoSlay.Helpers.WaitHelper).GetMethods().Where(m => m.Name == "Until" && m.GetParameters().Any(p => p.Name == "timeout" && p.ParameterType == typeof(TimeSpan?)));
        static void Prefix(ref TimeSpan? timeout) => timeout = TimeSpan.FromSeconds(90);
    }

    static void Shot(string name) { if (Mode.Contains("allmods")) Tree.Root.GetTexture().GetImage().SavePng($"user://fx_{name}.png"); }

    [HarmonyPatch(typeof(CombatRoomHandler), "HandleAsync")]
    static class Combat
    {
        static bool Prefix(ref Task __result) { if (_ran) return true; _ran = true; __result = Guard(); return false; }
    }

    static async Task Guard()
    {
        try
        {
            while (!(CombatManager.Instance.IsInProgress && Me.PlayerCombatState?.Phase == PlayerTurnPhase.Play)) await Wait(.1f);
            await Wait(1.5f);
            Engine.TimeScale = 1;
            NonInteractiveMode.AutoSlayerCheck = () => false; // 自动测试会跳过所有动作等待，录出来节奏是假的
            MegaCrit.Sts2.Core.Saves.SaveManager.Instance.PrefsSave.FastMode = Mode.Contains("fast") ? MegaCrit.Sts2.Core.Settings.FastModeType.Fast : MegaCrit.Sts2.Core.Settings.FastModeType.Normal;
            Entelechia.Settings.Effects = true; Entelechia.Settings.Figure = Mode.Contains("chibi") ? Entelechia.FigureStyle.Chibi : Entelechia.FigureStyle.Arknights; // 名字里带 chibi：用 Q 版小人
            await Script();
            Log("RESULT ok");
        }
        catch (Exception e) { Log("RESULT failed " + e); }
        Tree.Quit();
        await Task.Delay(100000);
    }

    static Player Me => LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState())!;
    static readonly PlayerChoiceContext Ctx = new ThrowingPlayerChoiceContext();
    static List<Creature> Foes => Me.Creature.CombatState!.HittableEnemies.ToList();

    static async Task Wait(float s) => await Tree.ToSignal(Tree.CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    static async Task<T> Add<T>(bool up = false) where T : CardModel
    {
        var c = Me.Creature.CombatState!.CreateCard<T>(Me);
        if (up) CardCmd.Upgrade(c, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.None);
        await CardPileCmd.AddGeneratedCardToCombat(c, PileType.Hand, Me);
        return c;
    }
    static async Task Play(CardModel c, Creature? at = null)
    {
        var done = false; c.Played += () => done = true;
        if (!c.TryManualPlay(at ?? (c.TargetType == TargetType.AnyEnemy ? Foes[0] : null))) { Log("cannot play " + c.GetType().Name); return; }
        for (var i = 0; !done && i < 900; i++) await Wait(.016f);
        while (RunManager.Instance.ActionExecutor.IsRunning) await Wait(.016f);
    }
    static async Task Clear()
    {
        foreach (var t in new[] { PileType.Hand, PileType.Draw, PileType.Discard, PileType.Exhaust }) await CardPileCmd.RemoveFromCombat(t.GetPile(Me).Cards.ToList(), skipVisuals: false);
        foreach (var e in Foes) { await CreatureCmd.SetMaxAndCurrentHp(e, 400); if (e.Block > 0) await CreatureCmd.LoseBlock(Ctx, e, 999, null); }
        await PlayerCmd.SetEnergy(9, Me);
    }
    static async Task Scene(string name, Func<Task> body) { await Clear(); if (Mode.Contains("multi")) await PowerCmd.Apply<WhirlingScythesPower>(Ctx, Me.Creature, 2, Me.Creature, null); await Wait(.8f); Log("begin " + name); await body(); Log("end " + name); }

    static async Task Line()
    {
        while (Foes.Count < 3) await CreatureCmd.Add(ModelDb.GetById<MonsterModel>(Foes[0].Monster!.Id).ToMutable(), Me.Creature.CombatState!);
        // 加出来的敌人没有站位，手动排开
        var spots = new[] { 1130f, 1400f, 1670f };
        foreach (var (e, i) in Foes.Select((e, i) => (e, i))) { var n = e.GetCreatureNode()!; n.GlobalPosition = new Vector2(spots[i], Foes[0].GetCreatureNode()!.GlobalPosition.Y); }
    }

    /// <summary>set-牌名-牌名…：一张张打过去。名字里夹 line 就先排开三个敌人，夹 fast 用快速模式，夹 up 用升级过的牌，夹 weak 让目标第一下就死，夹 again 再触发一次每回合的能力，夹 swap 每张牌换一次外观；如约归来默认 5 支心烛，many 14 支，none 没有。</summary>
    static async Task Set(string[] names)
    {
        if (names.Contains("line")) await Line();
        foreach (var name in names)
        {
            if (typeof(EntCard).Assembly.GetType("Entelechia.Cards." + name) is not { } type) continue;
            await Clear(); foreach (var p in Me.Creature.Powers.ToList()) await PowerCmd.Remove(p); await CreatureCmd.SetCurrentHp(Me.Creature, 40); if (Me.Creature.Block > 0) await CreatureCmd.LoseBlock(Ctx, Me.Creature, 999, null);
            async Task<CardModel> Make(Type t, PileType to) { var c = Me.Creature.CombatState!.CreateCard((CardModel)ModelDb.GetById<CardModel>(ModelDb.GetId(t)), Me); if (names.Contains("up") && c.IsUpgradable && to == PileType.Hand) CardCmd.Upgrade(c, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.None); await CardPileCmd.AddGeneratedCardToCombat(c, to, Me); return c; }
            foreach (var t in new[] { typeof(Extract), typeof(LastLetter), typeof(BloodPrimer) }) await Make(t, PileType.Exhaust); if (name == "AsPromised") for (var i = names.Contains("none") ? 5 : names.Contains("many") ? -9 : 0; i < 5; i++) await Make(typeof(Candle), PileType.Exhaust);
            foreach (var t in new[] { typeof(DefendEntelechia), typeof(StrikeEntelechia), typeof(Extract), typeof(Curtsy), typeof(RoseShadow) }) await Make(t, PileType.Draw);
            await Make(typeof(DefendEntelechia), PileType.Hand); await Make(typeof(Extract), PileType.Hand);
            if (name.Contains("Candle") || name.Contains("Flame") || name is "BurnedOut" or "RoomfulOfLight" or "MissCandler") await Candle.Give(Me, 3);
            if (name is "Scab" or "Replenish" or "RiverFerriesYou" or "NotADropSpilled" or "SmallSip" or "FallingScythe" or "BloodPursuit") await PowerCmd.Apply<BloodTracePower>(Ctx, Me.Creature, 9, Me.Creature, null);
            var card = await Make(type, PileType.Hand); if (name == "Twirl") await PlayerCmd.SetEnergy(3, Me); await Wait(1.1f);
            if (names.Contains("swap")) Entelechia.Settings.Figure = 1 - Entelechia.Settings.Figure; // 每张牌换一次外观
            Log("begin " + name); 
            if (names.Contains("weak")) { await Line(); await CreatureCmd.SetCurrentHp(Foes[0], 3); } // 第一下就打死目标，看后面的段数和动效会不会出错
            if (card.TargetType is TargetType.AnyAlly or TargetType.AllAllies) await CardCmd.AutoPlay(Ctx, card, card.TargetType == TargetType.AnyAlly ? Foes[0] : null); // 只有一个玩家，拿敌人顶替队友的位置
            else await Play(card); await Wait(1.25f);
            foreach (var p in Me.Creature.Powers.ToList()) if (names.Contains("again")) { Log("again " + name); await p.AfterPlayerTurnStart(Ctx, Me); await Wait(1f); await p.BeforeSideTurnEnd(Ctx, Me.Creature.Side, [Me.Creature]); await Wait(1f); }
            Log("end " + name);
        }
    }

    static async Task Script()
    {
        var all = Mode is "all" or "fast" or "stills";
        await CreatureCmd.SetMaxAndCurrentHp(Me.Creature, 72);
        if (Mode.StartsWith("set-")) { await Set(Mode.Split('-').Skip(1).ToArray()); return; }
        if (all || Mode.Contains("siphon")) await Scene("siphon", async () =>
        {
            var a = await Add<BloodGift>(); var b = await Add<Extract>(true); var c = await Add<CrossedScythes>(); var d = await Add<Replenish>(); await Wait(.9f);
            await Play(a); await Wait(1.3f); Shot("beads"); await Play(b); Shot("siphon"); await Wait(1.1f);
            await Play(await Add<BloodPrimer>()); await Wait(.9f); await Play(c); await Wait(1.2f);
            await Play(d); await Wait(1.2f);
        });
        if (all || Mode.Contains("candle")) await Scene("candle", async () =>
        {
            var a = await Add<LightCandles>(true); await Wait(.8f); await Play(a); Shot("candle"); await Wait(2.2f);
            await Play(PileType.Hand.GetPile(Me).Cards.OfType<Candle>().First()); await Wait(1.2f);
            await CardCmd.Exhaust(Ctx, PileType.Hand.GetPile(Me).Cards.OfType<Candle>().First()); await Wait(1.4f);
        });
        if (Mode.Contains("legs"))
        {
            await Line();
            await Scene("legs", async () =>
            {
                var g = await Add<BloodGift>(); var f = await Add<SixLeggedForm>(true); await Wait(.8f);
                await Play(f); await Wait(1.9f); await Play(g); await Wait(1f);
                for (var i = 0; i < 2; i++) { await Me.Creature.GetPower<SixLeggedFormPower>()!.AfterPlayerTurnStart(Ctx, Me); await Wait(1.3f); }
            });
        }
        if (Mode.Contains("river"))
            await Scene("river", async () =>
            {
                var r = await Add<SheIsTheRiver>(); var g = await Add<BloodGift>(); await Wait(.8f); await Play(r); await Wait(2.4f);
                await Play(g); await Wait(1f); var foe = Foes[0]; var p = Me.Creature.GetPower<SheIsTheRiverPower>()!; Creature[] all = [Me.Creature];
                for (var i = 0; i < 2; i++) { await CreatureCmd.Damage(Ctx, Me.Creature, 7, MegaCrit.Sts2.Core.ValueProps.ValueProp.Move, foe); await Wait(.8f); await p.AfterSideTurnEnd(Ctx, Me.Creature.Side, all); await Wait(.7f); }
                Log($"debt {Blood.Trace(Me)} hp {Me.Creature.CurrentHp}"); await p.AfterSideTurnEnd(Ctx, Me.Creature.Side, all); Log($"after hp {Me.Creature.CurrentHp}"); await Wait(2f);
            });
        if (Mode.Contains("stomp"))
        {
            await Line();
            await Scene("stomp", async () => { var a = await Add<SixLeggedTrample>(); await Wait(.8f); await Play(a); await Wait(2f); });
        }
        if (Mode.Contains("flood"))
        {
            await Line();
            await Scene("flood", async () => { var a = await Add<RiverOfBlood>(true); await Blood.Bleed(Ctx, Me, 12); await Wait(1.2f); await Play(a); await Wait(1.6f); });
        }
        if (Mode.Contains("throat"))
            await Scene("throat", async () => { var a = await Add<BladeAtThroat>(); await Wait(.8f); await Play(a); await Wait(1.6f); });
        if (Mode.Contains("letter"))
            await Scene("letter", async () =>
            {
                var a = await Add<LastLetter>(true); await Wait(.8f); await Play(a); await Wait(1.6f);
                await CardPileCmd.Add(a, PileType.Hand); await Wait(1.7f); await PlayerCmd.SetEnergy(9, Me); await Play(a); await Wait(1.7f);
            });
        if (Mode.Contains("guest"))
            await Scene("guest", async () =>
            {
                var a = await Add<UninvitedGuest>(); await Wait(.8f); await Play(a); await Wait(1.6f);
                for (var i = 0; i < 3; i++) await CardCmd.Exhaust(Ctx, await Add<DefendEntelechia>()); await Wait(2.2f);
            });
        if (Mode.Contains("part"))
            await Scene("part", async () =>
            {
                var a = await Add<PartingOfSoulAndFlesh>(true); await Candle.Give(Me, 4); await Wait(1.6f); await Play(a); await Wait(2.6f);
            });
        if (Mode.Contains("bye"))
        {
            await Line();
            await Scene("bye", async () =>
            {
                var r = await Add<WhereRosesBloom>(true); await Wait(.8f); await Play(r); await Wait(1.2f);
                var x = await Add<Extract>(); var y = await Add<SeverTies>(true); await Wait(.6f);
                await CardCmd.Exhaust(Ctx, x); await Wait(1.6f);
                await CardPileCmd.Add(x, PileType.Hand); await Wait(1.6f);
                await PowerCmd.Remove<WhereRosesBloomPower>(Me.Creature);
                await CardCmd.Exhaust(Ctx, y); await Wait(2f);
                await CardCmd.Exhaust(Ctx, x); await Wait(1.2f); await CardCmd.AutoPlay(Ctx, x, Foes[0]); await Wait(1.6f); // 依次道别就是这样把牌从消耗牌堆打出去的
            });
        }
        if (Mode.Contains("kill")) // 六足、惜别、玫瑰打到一半敌人死掉，最后一击结束战斗
        {
            await Line(); await Clear(); async Task Hp(params int[] v) { for (var i = 0; i < v.Length; i++) await CreatureCmd.SetMaxAndCurrentHp(Foes[i], v[i]); }
            await Play(await Add<SixLeggedForm>()); await Hp(5, 400, 400); await Me.Creature.GetPower<SixLeggedFormPower>()!.AfterPlayerTurnStart(Ctx, Me); await Wait(1f); Log("legs, foes " + Foes.Count);
            await Hp(6); await Candle.Give(Me, 3); await Play(await Add<PartingOfSoulAndFlesh>()); await Wait(1f); Log("part, foes " + Foes.Count);
            await PlayerCmd.SetEnergy(9, Me); await Play(await Add<WhereRosesBloom>()); while (Foes.Count > 1) await CreatureCmd.Kill(Foes[^1]); await Hp(3);
            await CardCmd.Exhaust(Ctx, await Add<Extract>()); await Wait(3f); Log("bloom, combat " + CombatManager.Instance.IsInProgress); return;
        }
        if (Mode.Contains("over")) // 新一批牌：六足形态里践踏、多段的抵喉和不速之客、浪没打完敌人先死光
        {
            await Line(); await Clear(); async Task Hp(params int[] v) { for (var i = 0; i < v.Length; i++) await CreatureCmd.SetMaxAndCurrentHp(Foes[i], v[i]); }
            await Play(await Add<SixLeggedForm>()); await Wait(.8f); await Hp(5, 400, 400); await PlayerCmd.SetEnergy(9, Me); await Play(await Add<SixLeggedTrample>()); await Wait(.3f); Shot("stomp"); await Wait(1f); Log("stomp, foes " + Foes.Count);
            await PowerCmd.Apply<WhirlingScythesPower>(Ctx, Me.Creature, 2, Me.Creature, null); await Play(await Add<BladeAtThroat>()); await Wait(.6f); await Play(await Add<UninvitedGuest>()); await Wait(.6f); await Play(await Add<LastLetter>()); await Wait(.8f); Log("multi, foes " + Foes.Count);
            await Blood.Bleed(Ctx, Me, 16); await PlayerCmd.SetEnergy(9, Me); await Hp(8, 8); await Play(await Add<RiverOfBlood>()); await Wait(2.5f); Log("flood, combat " + CombatManager.Instance.IsInProgress); return;
        }
        if (Mode.Contains("turn")) // 真的结束回合：血河倒数、六足自动出击
        {
            await Clear(); await Play(await Add<SheIsTheRiver>()); await Wait(1f); await Play(await Add<SixLeggedForm>()); await Wait(1f); await Play(await Add<BloodGift>());
            for (var i = 0; i < 4; i++)
            {
                var turn = Me.PlayerCombatState!.TurnNumber; Log($"turn {turn} hp {Me.Creature.CurrentHp} trace {Blood.Trace(Me)} river {Me.Creature.GetPowerAmount<SheIsTheRiverPower>()}"); Shot("turn" + turn);
                PlayerCmd.EndTurn(Me, false);
                for (var j = 0; j < 900 && !(Me.PlayerCombatState.TurnNumber > turn && Me.PlayerCombatState.Phase == PlayerTurnPhase.Play); j++) await Wait(.016f);
                await Wait(.4f);
            }
            Shot("legs"); return;
        }
        if (Mode.Contains("win")) // 打赢：机械足收回裙下
        {
            await Clear(); await Play(await Add<SixLeggedForm>()); await Wait(2f); Log("begin win"); while (Foes.Count > 0) await CreatureCmd.Kill(Foes[0]); Log("over " + CombatManager.Instance.IsOverOrEnding); await Wait(1.6f); Log("end win"); return;
        }
        if (Mode.Contains("die")) // 打到一半敌人先后倒光：动效要自己收场，不报错
        {
            while (Foes.Count < 2) await CreatureCmd.Add(ModelDb.GetById<MonsterModel>(Foes[0].Monster!.Id).ToMutable(), Me.Creature.CombatState!);
            await Clear(); await CreatureCmd.SetMaxAndCurrentHp(Foes[0], 14); await CreatureCmd.SetMaxAndCurrentHp(Foes[1], 22);
            await Blood.Bleed(Ctx, Me, 12); await Play(await Add<CrimsonConvergence>(true)); await Wait(3f); return;
        }
        if (all || Mode.Contains("conv"))
        {
            await Line();
            await Scene("convergence", async () =>
            {
                var a = await Add<BloodGift>(); var s = await Add<ScytheSweep>(); var b = await Add<CrimsonConvergence>(true); await Wait(.8f);
                await Play(a); await Wait(1f); await Play(s); await Wait(1.2f); await Play(b); await Wait(3f);
            });
        }
    }
}
