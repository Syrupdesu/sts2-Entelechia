using Entelechia;
using System.Reflection;
using Entelechia.Cards;
using Entelechia.Character;
using Entelechia.Core;
using Entelechia.Potions;
using Entelechia.Powers;
using Entelechia.Relics;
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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;

namespace EntelechiaTests;

[ModInitializer("Init")]
public static partial class Harness
{
    static string Mode => CommandLineHelper.GetValue("en-test") ?? "";
    static int _fail, _pass; static bool _started, _hold, _ran;
    static void Log(string s) => GD.Print("[EN] " + s);
    static void Check(bool ok, string what) { if (ok) _pass++; else { _fail++; Log("FAIL " + what); } }
    static void Eq(int got, int want, string what) => Check(got == want, $"{what}: got {got}, want {want}");

    public static void Init()
    {
        if (Mode == "") return;
        new Harmony("en.tests").PatchAll(typeof(Harness).Assembly);
        Log("harness armed: " + Mode);
    }

    // ── 驱动 ──
    [HarmonyPatch(typeof(CombatRoomHandler), "get_Timeout")]
    static class RoomTimeout { static void Postfix(ref TimeSpan __result) => __result = TimeSpan.FromMinutes(20); }

    [HarmonyPatch]
    static class Patience
    {
        static IEnumerable<MethodBase> TargetMethods() => typeof(MegaCrit.Sts2.Core.AutoSlay.Helpers.WaitHelper).GetMethods().Where(m => m.Name == "Until" && m.GetParameters().Any(p => p.Name == "timeout" && p.ParameterType == typeof(TimeSpan?)));
        static void Prefix(ref TimeSpan? timeout) => timeout = TimeSpan.FromSeconds(90);
    }

    [HarmonyPatch(typeof(NGame), "LaunchMainMenu")]
    static class Launch
    {
        static void Postfix(ref Task __result) => __result = Go(__result);
        static async Task Go(Task t)
        {
            await t;
            if (_started) return; _started = true;
            Settings.Effects = !CommandLineHelper.HasArg("en-nofx"); Settings.EffectVolume = 80;
            Settings.Figure = Mode == "chibi" ? FigureStyle.Chibi : FigureStyle.Arknights; // 上一次测试可能改过存盘的设置
            if (Mode == "settings") { try { await SettingsPages(); } catch (Exception e) { Check(false, "exception " + e); } Finish(); return; }
            if (Mode == "dump") { DumpCards(); Finish(); return; }
            if (CommandLineHelper.HasArg("en-instant")) MegaCrit.Sts2.Core.Saves.SaveManager.Instance.PrefsSave.FastMode = MegaCrit.Sts2.Core.Settings.FastModeType.Instant;
            Engine.TimeScale = double.Parse(CommandLineHelper.GetValue("en-speed") ?? "4");
            new AutoSlayer().Start(CommandLineHelper.GetValue("en-seed") ?? "SEED1");
        }
    }

    [HarmonyPatch(typeof(NCharacterSelectButton), "Select")]
    static class Pick
    {
        static bool Prefix(NCharacterSelectButton __instance)
        {
            if (Mode == "arena") { var want = CommandLineHelper.GetValue("en-char"); if (__instance.Character.Id.Entry == want) return true; foreach (var n in __instance.GetParent().GetChildren()) if (n is NCharacterSelectButton o && o.Character.Id.Entry == want) { o.Select(); return false; } Log("ARENAFAIL no character " + want); return true; }
            if (__instance.Character is TheEntelechia) return true;
            foreach (var n in __instance.GetParent().GetChildren())
                if (n is NCharacterSelectButton { Character: TheEntelechia } b) { b.Select(); if (Mode == "select") _ = SelectShot(); return false; }
            Check(false, "character button not found"); return true;
        }
    }
    static async Task SelectShot() { _hold = true; await Task.Delay(5000); Shot("charselect"); Finish(); }
    [HarmonyPatch(typeof(MegaCrit.Sts2.Core.AutoSlay.Helpers.UiHelper), "Click")]
    static class Hold { static bool Prefix(ref Task __result) { if (!_hold) return true; __result = Task.Delay(100000); return false; } }

    /// AutoSlay 用自动打出；这里改成真正的手动出牌，费用和计数才会照常走。
    [HarmonyPatch(typeof(CardCmd), "AutoPlay")]
    static class Manual
    {
        static bool Prefix(PlayerChoiceContext choiceContext, CardModel card, Creature? target, ref Task __result)
        {
            if (choiceContext is not BlockingPlayerChoiceContext || card.Pile?.Type != PileType.Hand) return true;
            __result = Play(card, target); return false;
        }
    }

    [HarmonyPatch(typeof(CombatRoomHandler), "HandleAsync")]
    static class Combat
    {
        static bool Prefix(CombatRoomHandler __instance, Rng random, CancellationToken ct, ref Task __result)
        {
            if (_ran) return true; _ran = true;
            Func<Task>? body = Mode switch { "scenario" => Rules, "cover" => Cover, "ending" => Ending, "look" => Look, "model" or "chibi" => ModelShots, "effects" => EffectSwitch, "over" => Over, "victory" => Victory, "arena" => Arena, _ => null };
            __result = body != null ? Guard(body) : Seeded(__instance, random, ct);
            return false;
        }
        /// 给牌组塞一批自己的牌和全部遗物，提高整局的覆盖率。
        static async Task Seeded(CombatRoomHandler h, Rng random, CancellationToken ct)
        {
            await Until(() => CombatManager.Instance.IsInProgress, 20);
            var pool = Solo.Where(c => c.Rarity is not CardRarity.Basic).ToList();
            for (var i = 0; i < 16; i++) await CardPileCmd.Add(Me.RunState.CreateCard(random.NextItem(pool)!, Me), PileType.Deck);
            foreach (var r in ModelDb.RelicPool<EntelechiaRelicPool>().AllRelics.Where(r => Me.Relics.All(x => x.Id != r.Id))) await RelicCmd.Obtain(r.ToMutable(), Me);
            Log("deck seeded: " + string.Join(",", Me.Deck.Cards.Select(c => c.GetType().Name)));
            await h.HandleAsync(random, ct);
        }
    }

    static async Task Guard(Func<Task> body)
    {
        try
        {
            await Until(() => CombatManager.Instance.IsInProgress && Me.PlayerCombatState?.Phase == PlayerTurnPhase.Play, 60);
            await Task.Delay(1500);
            await body();
        }
        catch (Exception e) { Check(false, "exception " + e); }
        Finish();
        await Task.Delay(100000);
    }
    static void Finish() { Log($"RESULT pass={_pass} fail={_fail}"); ((SceneTree)Engine.GetMainLoop()).Quit(_fail == 0 ? 0 : 1); }

    // ── 工具 ──
    static Player Me => LocalContext.GetMe(RunManager.Instance.DebugOnlyGetState())!;
    static readonly PlayerChoiceContext Ctx = new ThrowingPlayerChoiceContext();
    static List<Creature> Foes => Me.Creature.CombatState!.HittableEnemies.ToList();
    static Creature Foe => Foes[0];
    static int Energy => Me.PlayerCombatState!.Energy;
    static int Trace => Blood.Trace(Me);
    static List<CardModel> Pile(PileType t) => t.GetPile(Me).Cards.ToList();
    static int Hand => Pile(PileType.Hand).Count;
    static int Candles => Candle.InHand(Me).Count;
    static List<CardModel> Solo => ModelDb.CardPool<EntelechiaCardPool>().AllCards.Where(c => c.MultiplayerConstraint != CardMultiplayerConstraint.MultiplayerOnly && c is not Candle).ToList();

    static async Task Until(Func<bool> f, double sec) { var t = Time.GetTicksMsec(); while (!f()) { if (Time.GetTicksMsec() - t > sec * 1000) { Log("TIMEOUT"); return; } await Task.Delay(10); } }
    static async Task Play(CardModel card, Creature? target = null)
    {
        if (target == null && card.TargetType == TargetType.AnyEnemy)
        {
            if (Foes.Count == 0) { Log("no target right now (boss changing phase), skipped " + card.GetType().Name); return; }
            target = Foe;
        }
        if (!card.TryManualPlay(target)) { Check(false, $"cannot play {card.GetType().Name}"); return; }
        var played = false; card.Played += () => played = true;
        var t = Time.GetTicksMsec();
        while (!played && CombatManager.Instance.IsInProgress)
        {
            if (Time.GetTicksMsec() - t > 15000) { Check(false, $"stuck playing {card.GetType().Name}, pile={card.Pile?.Type}"); return; }
            await Task.Delay(10);
        }
        await Until(() => !RunManager.Instance.ActionExecutor.IsRunning, 10);
    }
    static async Task<int> Play<T>(bool up = false) where T : CardModel { var c = await Add<T>(PileType.Hand, up); return await Dmg(() => Play(c)); }
    static async Task Reset(int energy = 6)
    {
        foreach (var pw in Me.Creature.Powers.ToList()) await PowerCmd.Remove(pw);
        foreach (var e in Foes) { foreach (var pw in e.Powers.ToList()) await PowerCmd.Remove(pw); await CreatureCmd.SetMaxAndCurrentHp(e, 50000); if (e.Block > 0) await CreatureCmd.LoseBlock(Ctx, e, 9999, null); }
        foreach (var t in new[] { PileType.Hand, PileType.Exhaust, PileType.Discard, PileType.Draw }) await CardPileCmd.RemoveFromCombat(Pile(t), skipVisuals: false);
        if (Me.Creature.Block > 0) await CreatureCmd.LoseBlock(Ctx, Me.Creature, 9999, null);
        await CreatureCmd.SetMaxAndCurrentHp(Me.Creature, 5000);
        await PlayerCmd.SetEnergy(energy, Me);
    }
    static async Task<CardModel> Add(CardModel canon, PileType pile = PileType.Hand, bool up = false)
    {
        var c = Me.Creature.CombatState!.CreateCard(canon, Me);
        if (up && c.IsUpgradable) CardCmd.Upgrade(c, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.None);
        await CardPileCmd.AddGeneratedCardToCombat(c, pile, Me);
        return c;
    }
    static Task<CardModel> Add<T>(PileType pile = PileType.Hand, bool up = false) where T : CardModel => Add(ModelDb.Card<T>(), pile, up);
    static async Task Fill(int n, PileType pile) { for (var i = 0; i < n; i++) await Add<DefendEntelechia>(pile); }
    static async Task<int> Dmg(Func<Task> f) { var es = Foes; var h = es.Sum(e => e.CurrentHp); await f(); return h - es.Sum(e => e.CurrentHp); }
    static Task Bleed(int n) => Blood.Bleed(Ctx, Me, n);
    static async Task<T> Power<T>(int n = 1, Creature? on = null) where T : PowerModel { on ??= Me.Creature; await PowerCmd.Apply<T>(Ctx, on, n, Me.Creature, null); return on.GetPower<T>()!; }
    static async Task NextTurn()
    {
        var turn = Me.PlayerCombatState!.TurnNumber;
        PlayerCmd.EndTurn(Me, false);
        await Until(() => Me.PlayerCombatState!.TurnNumber > turn && Me.PlayerCombatState.Phase == PlayerTurnPhase.Play, 60);
        await Until(() => !RunManager.Instance.ActionExecutor.IsRunning, 10);
        await Task.Delay(300);
        // 敌人回合里可能加格挡，清掉才量得准
        foreach (var e in Foes) if (e.Block > 0) await CreatureCmd.LoseBlock(Ctx, e, 9999, null);
    }
    /// 真正发生的等待，秒。
    static List<float>? _waits;
    [HarmonyPatch(typeof(Cmd), "WaitInternal")]
    static class Waits { static void Prefix(SceneTreeTimer timer) => _waits?.Add((float)timer.TimeLeft); }
    static async Task<List<float>> Waited(Func<Task> f) { _waits = []; try { await f(); return _waits; } finally { _waits = null; } }

    /// 攻击命中的收血不停顿；其他收血照旧。自动测试平时跳过全部等待，这里临时恢复普通速度。
    static async Task Pace()
    {
        var prefs = MegaCrit.Sts2.Core.Saves.SaveManager.Instance.PrefsSave;
        var (fast, auto) = (prefs.FastMode, NonInteractiveMode.AutoSlayerCheck);
        await Reset(); await CreatureCmd.SetCurrentHp(Me.Creature, 4000); await Bleed(30); var hp = Me.Creature.CurrentHp;
        try
        {
            prefs.FastMode = MegaCrit.Sts2.Core.Settings.FastModeType.Normal; NonInteractiveMode.AutoSlayerCheck = () => false;
            Task Hit() => Me.Creature.GetPower<BloodTracePower>()!.AfterDamageGiven(Ctx, Me.Creature, new DamageResult(Foe, ValueProp.Move) { UnblockedDamage = 5 }, ValueProp.Move, Foe, _paceCard);
            _paceCard = await Add<StrikeEntelechia>();
            var slow = await Waited(() => BloodTracePower.Siphon(Ctx, Me, 1));
            Check(slow.Count >= 2, $"other siphons keep their pause: {slow.Count}"); Eq(Trace, 29, "pace siphon"); Eq(Me.Creature.CurrentHp, hp + 1, "pace siphon heals");
            var quick = await Waited(Hit);
            Eq(quick.Count, 0, "attack siphon has no pause"); Eq(Trace, 28, "pace hit siphons"); Eq(Me.Creature.CurrentHp, hp + 2, "pace hit heals");
            var after = await Waited(async () => { await Hit(); await Cmd.Wait(0.05f); });
            Eq(after.Count, 1, "waits after an attack siphon still count");
            var river = await Add<RiverOfBlood>(); var t = Time.GetTicksMsec();
            var all = await Waited(() => Play(river));
            Log($"rules pace: river on {Foes.Count} foes, {Time.GetTicksMsec() - t} ms at x{Engine.TimeScale}, waits {all.Count} = {all.Sum():0.00}s");
        }
        finally { prefs.FastMode = fast; NonInteractiveMode.AutoSlayerCheck = auto; }
    }
    static CardModel? _paceCard;
    static async Task<T> With<T>() where T : RelicModel => (T)await RelicCmd.Obtain(ModelDb.Relic<T>().ToMutable(), Me);

    /// 选牌替身：先选符合条件的，最多 take 张。
    sealed class Picker(Func<CardModel, bool> want, int take = 99) : ICardSelector
    {
        public List<CardModel> Options = [];
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int min, int max)
        {
            Options = options.ToList();
            return Task.FromResult<IEnumerable<CardModel>>(Options.OrderByDescending(want).Take(Math.Clamp(take, min, max)).ToList());
        }
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> o, IReadOnlyList<CardRewardAlternative> a) => throw new NotSupportedException();
    }
    static async Task<Picker> Choosing(Func<CardModel, bool> want, Func<Task> f, int take = 99) { var p = new Picker(want, take); using (CardSelectCmd.PushSelector(p)) await f(); return p; }

    static void Shot(string name)
    {
        try { ((SceneTree)Engine.GetMainLoop()).Root.GetTexture()?.GetImage()?.SavePng("user://en_" + name + ".png"); Log("shot " + name); }
        catch (Exception e) { Log("no shot: " + e.Message); }
    }

    // ── 导出所有角色的牌面，给 balance/ 里的静态检查当数据 ──
    static void DumpCards()
    {
        foreach (var pool in ModelDb.AllCardPools)
            foreach (var c in pool.AllCards)
                try
                {
                    var u = c.ToMutable(); if (u.IsUpgradable) { u.UpgradeInternal(); u.FinalizeUpgradeInternal(); }
                    object Side(CardModel m) => new { cost = m.EnergyCost.CostsX ? -9 : m.EnergyCost.GetWithModifiers(CostModifiers.None), text = m.GetDescriptionForPile(PileType.None), kw = m.Keywords.Select(k => k.ToString()).ToArray(), vars = m.DynamicVars.ToDictionary(v => v.Key, v => v.Value.BaseValue) };
                    Log("DUMP " + System.Text.Json.JsonSerializer.Serialize(new { pool = pool.Id.Entry, id = c.Id.Entry, title = c.Title, rarity = c.Rarity.ToString(), type = c.Type.ToString(), target = c.TargetType.ToString(), mp = c.MultiplayerConstraint.ToString(), b = Side(c.ToMutable()), u = Side(u) }, new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
                }
                catch (Exception e) { Log($"DUMPFAIL {c.Id.Entry} {e.GetType().Name} {e.Message}"); }
        Check(true, "dump");
    }

    // ── 静态检查：文案、卡图、与获批卡表的一致性 ──
    static void Texts(CardModel c)
    {
        foreach (var up in new[] { false, true })
        {
            var m = c.ToMutable(); if (up) { if (!m.IsUpgradable) continue; m.UpgradeInternal(); m.FinalizeUpgradeInternal(); }
            var d = m.GetDescriptionForPile(PileType.None);
            Check(d.Length > 0 && !d.Contains('{') && !d.Contains(".description") && !d.Contains('!'), $"text {c.Id.Entry} up={up}: {d}");
            foreach (var tip in m.HoverTips) _ = tip.ToString();
            Log($"card {c.Id.Entry}{(up ? "+" : "")} [{m.EnergyCost.GetWithModifiers(CostModifiers.None)}] {m.Title}: {d.Replace("\n", " / ")}");
        }
        Check(ResourceLoader.Exists(((EntCard)c).CustomPortraitPath), "portrait " + c.Id.Entry);
    }
    static void Table()
    {
        using var r = new StreamReader(typeof(Harness).Assembly.GetManifestResourceStream("cards.txt")!);
        var rows = r.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Split('|')).ToDictionary(p => p[0]);
        var cards = Solo.Where(c => c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare).ToList();
        Eq(cards.Count, rows.Count, "pool size vs approved table");
        if (MegaCrit.Sts2.Core.Localization.LocManager.Instance.Language != "zhs") return;
        foreach (var c in cards)
        {
            if (!rows.TryGetValue(c.Title, out var p)) { Check(false, "not in table " + c.Title); continue; }
            Check(c.Rarity.ToString()[0] == p[1][0], $"rarity {c.Title}");
            Check(c.Type == p[2] switch { "攻" => CardType.Attack, "技" => CardType.Skill, _ => CardType.Power }, $"type {c.Title}");
            Check(p[3] == "X" ? c.EnergyCost.CostsX : c.EnergyCost.Canonical == int.Parse(p[3]), $"cost {c.Title}: {c.EnergyCost.Canonical} want {p[3]}");
            var u = c.ToMutable(); u.UpgradeInternal(); u.FinalizeUpgradeInternal();
            var m = System.Text.RegularExpressions.Regex.Match(p[6], @"(\d) 费");
            if (p[3] != "X") Eq(u.EnergyCost.GetWithModifiers(CostModifiers.None), m.Success ? int.Parse(m.Groups[1].Value) : int.Parse(p[3]), $"upgraded cost {c.Title}");
            Check(c.Keywords.Contains(CardKeyword.Exhaust) == (p[5].Split('。').Contains("消耗")), $"exhaust {c.Title}");
        }
    }

    // ── 每张牌升级前后的数值：伤害（*=对每个敌人）、格挡、血痕、心烛 ──
    const string Numbers = """
        StrikeEntelechia 6/9 0 0 0|DefendEntelechia 0 5/8 0 0|BloodPrimer 0 0 2/1 0|Extract 8/11 0 0 0|Candle 4/6 0 0 0|RiverFerriesYou 20/30 0 0 0
        RoseShadow 10/14 0 0 0|ScytheSweep 5/7* 0 0 0|BladeAtThroat 8/9 0 0 0|SweepAway 8/11 0 0 0|PassingGlance 7 0 0 0|CandleSnips 7/9 0 0 1|SmallSip 9/11 0 0 0
        BloodThread 7/10 0 1 0|HeavyScythe 18/23 0 0 0|DrawBlood 8/10 0 0 0|LittlePomegranate 5/7* 5/7 0 0|LowerTheScythe 0 7/9 0 0|LightCandles 4/6 2/3 0 2/3|CandleShadow 0 6/9 0 1
        TidyUp 0 0 0 0|LayToRest 0 7/10 0 0|BloodVeil 0 12/16 2 0|EveryDropSpeaks 0 0 3 0|Curtsy 0 8/11 0 0|FalseEars 0 7/8 0 0
        CrossedScythes 15/20 0 0 0|RiverOfBlood 5* 0 0 0|FallingScythe 21/27 0 0 0|BorrowedFlame 7 0 0 0|LastLetter 10 0 0 0|UninvitedGuest 11/15 0 0 0|NotADropSpilled 13/18 0 0 0
        BloodPursuit 8/9 0 0 0|GentleInterrogation 7/11 0 0 0|Wither 8/12 0 0 0|SixLeggedTrample 10/13* 5/6* 0 0|WhetWithBlood 0 0 3 0|BoxOfCandles 0 0 0 7/9|TendTheFlame 0 7 0 0
        BloodGift 0 0 4 0|Scab 0 6/9 0 0|DonTheSkin 0 12/16 0 0|Safehouse 0 8/11 0 0|CrimsonConvergence 30/40* 0 0 0|SeverTies 16/21 0 0 0|FerryAcross 16/21* 0 0 0|BloodlessDeath 0 0 1 1
        LongWait 10 0 0 0|LayDownTheScythe 0 22/28 0 0
        """;
    static async Task CardNumbers()
    {
        var all = Solo.Append(ModelDb.Card<Candle>()).ToDictionary(c => c.GetType().Name);
        foreach (var row in Numbers.Split(['|', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = row.Split(' ');
            foreach (var up in new[] { false, true })
            {
                int Want(string s) { var each = s.EndsWith('*'); var v = s.TrimEnd('*').Split('/'); return int.Parse(up ? v[^1] : v[0]) * (each ? Foes.Count : 1); }
                if (p[0] is "ScytheSweep" or "LayToRest") await NextTurn(); await Reset(); var card = await Add(all[p[0]], PileType.Hand, up); var e0 = Energy; var cost = card.EnergyCost.GetWithModifiers(CostModifiers.All);
                var got = await Dmg(() => Play(card)); var n = p[0] + (up ? "+" : "");
                Eq(got, Want(p[1]), n + " damage"); Eq(Me.Creature.Block, Want(p[2]), n + " block"); Eq(Trace, Want(p[3]), n + " trace"); Eq(Candles, Want(p[4]), n + " candles");
                Eq(5000 - Me.Creature.CurrentHp, Want(p[3]), n + " hp paid");
                Eq(Energy, e0 - cost + (p[0] == "BloodPrimer" ? 1 : p[0] is "BloodGift" or "BloodlessDeath" ? up ? 2 : 1 : 0), n + " energy");
                Check(card.Pile?.Type == (card.Keywords.Contains(CardKeyword.Exhaust) ? PileType.Exhaust : PileType.Discard), $"{n} went to {card.Pile?.Type}");
            }
        }
        Log($"rules numbers done pass={_pass} fail={_fail}");
    }

    // ── 规则 ──
    static async Task Rules()
    {
        Check(Me.Creature.MaxHp == 72 || Me.Relics.Count > 1, "starting hp"); Eq(Me.Deck.Cards.Count(c => c is EntCard), 10, "starting deck");
        Check(Me.Relics.Any(r => r is BareSilverChain), "starting relic");
        Shot("combat_start");
        foreach (var r in Me.Relics.Where(r => r is not BareSilverChain).ToList()) await RelicCmd.Remove(r);
        var pool = ModelDb.CardPool<EntelechiaCardPool>().AllCards.ToList();
        Log($"pool {pool.Count}: " + string.Join(" ", pool.GroupBy(c => c.Rarity).Select(g => g.Key + "=" + g.Count())));
        foreach (var c in pool.Append(ModelDb.Card<Candle>())) Texts(c);
        Table(); Check(pool.All(c => c is not Candle), "candle must not be in the pool");
        foreach (var r in ModelDb.RelicPool<EntelechiaRelicPool>().AllRelics.Append(ModelDb.Relic<BloodCrystalChain>())) { var d = r.ToMutable().DynamicDescription.GetFormattedText(); Check(!d.Contains('{') && r.Icon != null, "relic " + d); Log($"relic {r.Id.Entry} {r.Rarity}: {d}"); }
        foreach (var q in ModelDb.PotionPool<EntelechiaPotionPool>().AllPotions) { var d = q.ToMutable().DynamicDescription.GetFormattedText(); Check(!d.Contains('{'), "potion " + d); Log($"potion {q.Id.Entry}: {d}"); }
        var stats = MegaCrit.Sts2.Core.Saves.SaveManager.Instance.Progress.GetOrCreateCharacterStats(ModelDb.GetId<TheEntelechia>());
        Eq(stats.MaxAscension, 10, "ascension open");

        // 补到 3 名敌人，群攻、每名敌人各萃一次才测得到
        for (var want = int.Parse(CommandLineHelper.GetValue("en-foes") ?? "1"); Foes.Count < want;) await CreatureCmd.Add(ModelDb.GetById<MonsterModel>(Foe.Monster!.Id).ToMutable(), Me.Creature.CombatState!);
        await CoreRules(); await CardNumbers(); await ScytheRules(); await CandleRules(); await FarewellRules(); await BloodRules(); await OtherRules(); await RelicRules(); await Look();
    }

    const MegaCrit.Sts2.Core.ValueProps.ValueProp Raw = MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered;
    static async Task Calm() { foreach (var e in Foes) await CreatureCmd.Stun(e); }
    static Task Struck(int n) => CreatureCmd.Damage(Ctx, Me.Creature, n, Raw, Foe);
    static Task Armor(int n) => CreatureCmd.GainBlock(Me.Creature, n, Raw, null);

    static async Task CoreRules()
    {
        // 流血记成血痕；回合结束干涸三分之一（向上取整）
        await Reset(); await Bleed(10); Eq(Trace, 10, "bleed makes trace"); Eq(Me.Creature.CurrentHp, 4990, "bleed costs hp");
        await Calm(); await NextTurn(); Eq(Trace, 6, "a third dries"); await Calm(); await NextTurn(); Eq(Trace, 4, "a third dries again"); for (var i = 0; i < 3; i++) { await Calm(); await NextTurn(); } Eq(Me.Creature.GetPowerAmount<BloodTracePower>(), 0, "trace runs out");
        await Reset(); await Power<IntangiblePower>(9); await Calm();
        await Bleed(10); Eq(Trace, 1, "only real hp loss becomes trace");
        // 敌人打掉的生命一半成痕；被格挡的部分、自己造成的不算
        await Reset(); await Struck(21); Eq(Trace, 10, "half of enemy damage"); await Struck(1); Eq(Trace, 10, "1 damage leaves nothing");
        await Reset(); await Armor(15); await Struck(20); Eq(Trace, 2, "only unblocked damage"); await Reset(); await CreatureCmd.Damage(Ctx, Me.Creature, 20, Raw, Me.Creature); Eq(Trace, 0, "self damage is not a wound");
        await Reset(); await NextTurn(); var lost = 5000 - Me.Creature.CurrentHp; Check(Trace <= lost / 2 && (lost < 6 || Trace > 0), $"real enemy turn: lost {lost}, trace {Trace}"); Log($"enemy turn lost={lost} trace={Trace}");
        // 流血无视格挡
        await Reset(); await Armor(20); await Bleed(4); Eq(Me.Creature.Block, 20, "bleed ignores block"); Eq(Trace, 4, "bleed ignores block trace");
        // 普通攻击每次命中收 1；萃血额外收；不超过血痕；被格挡不收；对多名敌人各收一次
        await Reset(); await Bleed(10); await Play<StrikeEntelechia>(); Eq(Trace, 9, "any hit recovers 1"); Eq(Me.Creature.CurrentHp, 4991, "any hit heals 1");
        await Reset(); await Bleed(10); await Play<Extract>(); Eq(Trace, 6, "siphon 3 + 1"); Eq(Me.Creature.CurrentHp, 4994, "siphon heals");
        await Reset(); await Bleed(2); await Play<Extract>(); Eq(Trace, 0, "siphon capped"); Eq(Me.Creature.CurrentHp, 5000, "siphon never overheals");
        await Reset(); await Bleed(10); await CreatureCmd.GainBlock(Foe, 500, Raw, null); await Play<Extract>(); Eq(Trace, 10, "blocked hit does not siphon");
        await Reset(); await Bleed(10); await Play<RoseShadow>(); Eq(Trace, 6, "siphon per hit");
        await Reset(); await Bleed(20); await NextTurn(); await Reset(); await Bleed(20); await Play<ScytheSweep>(); Eq(Trace, 20 - 2 * Foes.Count, "siphon per enemy");
        await Reset(3); await Fill(5, PileType.Draw); await Play<BloodlessDeath>(true); Eq(Energy, 5, "actuality energy"); Eq(Hand, 3, "actuality hand"); Eq(Candles, 1, "actuality candle"); Eq(Trace, 1, "actuality bleeds");
        Log($"rules core done pass={_pass} fail={_fail} foes={Foes.Count}");
    }

    static async Task ScytheRules()
    {
        await NextTurn(); await Reset(); Eq(await Play<ScytheSweep>(), 5 * Foes.Count, "sweep first"); Eq(await Play<ScytheSweep>(), 10 * Foes.Count, "sweep again");
        await NextTurn(); await Reset(); await Play<DefendEntelechia>(); Eq(await Play<ScytheSweep>(), 5 * Foes.Count, "sweep needs an attack"); await NextTurn(); await Reset(); await Play<Candle>(); Eq(await Play<ScytheSweep>(), 10 * Foes.Count, "candle counts as attack");
        // 镰抵咽喉：只影响下一张攻击牌，每段都加
        await Reset(); await Play<BladeAtThroat>(); Eq(await Play<RoseShadow>(), 18, "edge on both hits"); Eq(await Play<StrikeEntelechia>(), 6, "edge spent");
        await Reset(); await Play<BladeAtThroat>(); Eq(await Play<BladeAtThroat>(), 12, "edge on edge"); Eq(await Play<StrikeEntelechia>(), 10, "edge restacks once");
        await Reset(); await Play<BladeAtThroat>(); await Play<DefendEntelechia>(); Eq(await Play<StrikeEntelechia>(), 10, "skills keep edge");
        await Reset(); await Play<BladeAtThroat>(); await NextTurn(); await PlayerCmd.SetEnergy(5, Me); Eq(await Play<StrikeEntelechia>(), 10, "edge waits across turns");
        await Reset(); await Play<LowerTheScythe>(); Eq(await Play<StrikeEntelechia>(), 9, "lowered scythe next attack"); Eq(await Play<StrikeEntelechia>(), 6, "lowered scythe once");
        // 血流成河
        await Reset(); await Bleed(9); Eq(await Play<RiverOfBlood>(), 15 * Foes.Count, "river 9 trace"); await Reset(); await Bleed(9); Eq(await Play<RiverOfBlood>(true), 20 * Foes.Count, "river+ 9 trace");
        // 起舞
        await Reset(3); await Bleed(20); Eq(await Play<Twirl>(), 15 * Foes.Count, "twirl x3"); Eq(Energy, 0, "twirl spends all"); Eq(Trace, 20 - 6 * Foes.Count, "twirl siphon");
        await Reset(0); Eq(await Play<Twirl>(), 0, "twirl x0");
        // 坠镰：有血痕就便宜 1 点，流几次都一样
        await Reset(); var fall = await Add<FallingScythe>(); int Cost() => fall.EnergyCost.GetWithModifiers(CostModifiers.All);
        Eq(Cost(), 3, "falling 3"); await Bleed(3); Eq(Cost(), 3, "falling needs 4"); await Bleed(1); Eq(Cost(), 2, "falling 2"); await Bleed(4); Eq(Cost(), 1, "falling 1"); await Bleed(30); Eq(Cost(), 0, "falling floor");
        // 血镰回旋只管多段
        await Reset(); await Power<WhirlingScythesPower>(); Eq(await Play<StrikeEntelechia>(), 6, "whirl ignores later singles"); Eq(await Play<CrossedScythes>(), 20, "whirl adds hit"); await Calm(); await NextTurn(); Eq(await Play<StrikeEntelechia>(), 12, "whirl doubles the first attack"); Eq(await Play<StrikeEntelechia>(), 6, "whirl only the first");
        await Reset(9); await Play<WhirlingScythes>(); await Play<WhirlingScythes>(true); Eq(await Play<CrossedScythes>(), 25, "two whirls add 2 hits"); await Calm(); await NextTurn(); Eq(await Play<StrikeEntelechia>(), 18, "two whirls triple the first attack"); Eq(await Play<StrikeEntelechia>(), 6, "two whirls leave later singles");
        // 引血成刃与越舞越深
        await Reset(); await Play<WhetWithBlood>(); Eq(await Play<CrossedScythes>(), 21, "whet per hit"); await NextTurn(); Eq(await Play<CrossedScythes>(), 15, "whet ends");
        await Reset(9); await Play<DeeperTheDance>(); await Play<CrossedScythes>(); Eq(Me.Creature.GetPowerAmount<StrengthPower>(), 0, "dance 3 hits"); await Play<CrossedScythes>(); Eq(Me.Creature.GetPowerAmount<StrengthPower>(), 1, "dance 6 hits");
        await Reset(9); await Play<DeeperTheDance>(true); await Play<CrossedScythes>(); await Play<RoseShadow>(); Eq(Me.Creature.GetPowerAmount<StrengthPower>(), 1, "dance+ 5 hits");
        // 葬花
        await NextTurn(); await Reset(9); Eq(await Play<ScatteredPetals>(), 10, "petals alone"); await Play<StrikeEntelechia>(); await Play<DefendEntelechia>(); Eq(await Play<ScatteredPetals>(), 20, "petals after 2 attacks"); await NextTurn(); await Reset(); Eq(await Play<ScatteredPetals>(true), 14, "petals+ resets");
        Log($"rules scythe done pass={_pass} fail={_fail}");
    }

    static async Task CandleRules()
    {
        // 吹熄：被别的效果消耗时燃烧两次；打出不触发
        await Reset(); await Add<Candle>(); await Fill(3, PileType.Draw); Eq(await Play<TidyUp>(), 4, "snuffed by tidy up"); Eq(Me.Creature.Block, 3 + 2, "snuff block"); Eq(Hand, 1, "snuff draws");
        await Reset(); var up = await Add<Candle>(PileType.Hand, true); Eq(await Dmg(() => CardCmd.Exhaust(Ctx, up)), 6, "snuffed candle+"); await Reset(); await Play<Candle>(); Eq(Me.Creature.Block, 0, "played candle does not burn");
        await Reset(); await Add<Candle>(); await Power<CandleWaxPower>(2); await Fill(1, PileType.Draw); Eq(await Play<TidyUp>(), 8, "wax on snuff");
        await Reset(); for (var i = 0; i < 3; i++) await Add<Candle>(); Eq(await Dmg(async () => await Choosing(_ => true, () => Play<SortBelongings>())), 12, "sort snuffs 3"); Eq(Me.Creature.Block, 15 + 6, "sort + snuff block");
        // 点烛：连同原有的一起燃烧。烛剪：有烛再命中，无烛给烛
        await Reset(); await Add<Candle>(); Eq(await Play<LightCandles>(), 6, "light burns old and new"); Eq(Me.Creature.Block, 3, "light block"); Eq(Candles, 3, "light keeps");
        await Reset(); await Play<CandleSnips>(); Eq(Candles, 1, "snips gives"); Eq(await Play<CandleSnips>(), 14, "snips hits twice"); Eq(Candles, 1, "snips gives no more"); await Power<WhirlingScythesPower>(); Eq(await Play<CandleSnips>(), 21, "snips whirls");
        // 回合末燃烧并保留；真的在手里才烧
        await Reset(); var k1 = await Add<Candle>(); var k2 = await Add<Candle>(PileType.Hand, true); await Fill(9, PileType.Draw); await Add<Candle>(PileType.Discard); Eq(await Dmg(NextTurn), 2 + 3, "burn at end of turn"); Eq(Candles, 2, "candles stay"); Check(k1.Pile?.Type == PileType.Hand && k2.Pile?.Type == PileType.Hand, "same candles stay");
        await Reset(); await Add<Candle>(); await Add<Candle>(); await Power<CandleWaxPower>(2); Eq(await Dmg(NextTurn), 8, "candle wax");
        await Reset(); await Add<Candle>(); await Power<EverburningLightPower>(); Eq(await Dmg(NextTurn), 2 * Foes.Count, "everburning hits all");
        await Reset(); await Add<Candle>(); await CreatureCmd.GainBlock(Foe, 999, MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered, null); await Power<StrengthPower>(5); Eq(await Dmg(NextTurn), 2, "burn ignores block and strength");
        await Reset(); await Add<Candle>(); await Add<Candle>(); await Add<Candle>(); Eq(await Play<RoomfulOfLight>(), 12, "roomful 3x2x2"); Eq(Candles, 3, "roomful keeps candles"); Eq(await Play<RoomfulOfLight>(true), 18, "roomful+");
        await Reset(); await Add<Candle>(); await Add<Candle>(); Eq(await Play<BorrowedFlame>(), 13, "borrowed flame 2"); Eq(await Play<BorrowedFlame>(true), 15, "borrowed flame+ 2"); await Play<TendTheFlame>(); Eq(Me.Creature.Block, 11, "tend 2");
        // 惜别
        await Reset(); for (var i = 0; i < 4; i++) await Add<Candle>(); Eq(await Play<PartingOfSoulAndFlesh>(), 4 * (7 + 4), "parting 4"); Eq(Candles, 0, "parting snuffs"); Eq(Pile(PileType.Exhaust).Count, 4, "parting exhausts");
        // 燃尽：打出和吹熄都算
        // 燃尽：打出全部心烛并抽等量的牌；坎德勒小姐对打出和留着都给格挡
        await Reset(); for (var i = 0; i < 3; i++) await Add<Candle>(); await Fill(9, PileType.Draw); Eq(await Play<BurnedOut>(), 12, "burned out plays 3"); Eq(Hand, 3, "burned out draws 3"); Eq(Candles, 0, "burned out uses all"); await Reset(); await Fill(3, PileType.Draw); await Play<BurnedOut>(); Eq(Hand, 0, "burned out without candles");
        await Reset(); await Power<MissCandlerPower>(2); await Play<Candle>(); await Play<Candle>(); Eq(Me.Creature.Block, 4, "miss candler on play");
        // 晚宴
        await Reset(3); await Power<MissCandlerPower>(1); Eq(await Play<CandlelitDinner>(), 36, "dinner x3"); Eq(Hand, 0, "dinner skips the hand"); Eq(Me.Creature.Block, 9, "dinner counts as played"); Eq(Pile(PileType.Exhaust).Count, 9, "dinner exhausts"); await Reset(0); Eq(await Play<CandlelitDinner>(true), 8, "dinner+ x0"); await Reset(); await Play<EverburningLight>(); Eq(Candles, 2, "light brings candles"); await Play<CandleWax>(); Eq(Candles, 3, "wax brings a candle");
        // 手牌满时多余的心烛进弃牌堆，不会超过上限
        await Reset(); await Fill(9, PileType.Hand); await Play<BoxOfCandles>(true); Eq(Candles, 0, "box into a full hand"); await Reset(); await Fill(4, PileType.Hand); await Play<BoxOfCandles>(); Eq(Candles, 3, "box fills up"); await Reset(); await Fill(9, PileType.Hand); await Play<LightCandles>(); Eq(Hand, 10, "hand cap");
        // 能力
        await Reset(); await Power<CandleMakerPower>(2); await NextTurn(); Eq(Candles, 2, "candle maker");
        await Reset(); await Power<MissCandlerPower>(3); await Add<Candle>(); await Add<Candle>(); foreach (var e in Foes) await CreatureCmd.Stun(e); var blk = 0; Me.Creature.BlockChanged += Track; await NextTurn(); Me.Creature.BlockChanged -= Track; Eq(blk, 6 + 2, "miss candler + candle block");
        void Track(int from, int to) => blk = Math.Max(blk, to);
        Log($"rules candle done pass={_pass} fail={_fail}");
    }

    static async Task FarewellRules()
    {
        await NextTurn(); await Reset(); await Add<StrikeEntelechia>(); Eq(await Play<SweepAway>(), 13, "sweep away an attack"); Eq(Me.Creature.Block, 0, "attack gives no block");
        await Reset(); await Add<DefendEntelechia>(); Eq(await Play<SweepAway>(), 8, "sweep away a skill"); Eq(Me.Creature.Block, 5, "skill gives block"); await Reset(); await Add<Candle>(); Eq(await Play<SweepAway>(), 8 + 5 + 4, "sweep away a candle");
        await NextTurn(); await Reset(); await Play<LayToRest>(); Eq(Me.Creature.Block, 7, "lay nothing"); await NextTurn(); await Reset(); await Play<Candle>(); await Play<Candle>(); await Fill(1, PileType.Discard); await Choosing(_ => true, () => Play<LayToRest>()); Eq(Me.Creature.Block, 7 + 6, "lay counts this turn");
        // 善后、清扫
        await Reset(); var junk = await Add<StrikeEntelechia>(); await Fill(3, PileType.Draw); await Choosing(c => c == junk, () => Play<TidyUp>()); Check(junk.Pile?.Type == PileType.Exhaust, "tidy exhausts"); Eq(Hand, 1, "tidy draws"); Eq(Me.Creature.Block, 3, "tidy block"); await Reset(); await Fill(3, PileType.Draw); await Play<TidyUp>(true); await Reset(); await Add<StrikeEntelechia>(); await Fill(3, PileType.Draw); await Play<TidyUp>(true); Eq(Hand, 1, "tidy+ still draws 1"); Eq(Me.Creature.Block, 5, "tidy+ block"); await Reset(); await Fill(3, PileType.Draw); await Play<TidyUp>(true); Eq(Hand, 0, "tidy needs fuel"); Eq(Me.Creature.Block, 0, "tidy needs fuel for block");
        // 重逢：不能取回重逢；归来触发玫瑰
        await Reset(); await Add<Reunion>(PileType.Exhaust); var back = await Add<LastLetter>(PileType.Exhaust); await Power<WhereRosesBloomPower>(5); var gone = await Add<StrikeEntelechia>(); Eq(await Dmg(() => CardCmd.Exhaust(Ctx, gone)), 5 * Foes.Count, "roses bloom on exhaust"); await CreatureCmd.LoseBlock(Ctx, Me.Creature, 9999, null);
        Picker pick = null!; Eq(await Dmg(async () => pick = await Choosing(c => c is LastLetter, async () => await Play(await Add<Reunion>()))), 10 * Foes.Count, "roses bloom damage"); Eq(Me.Creature.Block, 10, "roses bloom block");
        Check(pick.Options.All(c => c is not Reunion), "reunion excluded"); Check(back.Pile?.Type == PileType.Hand, "letter returns"); Eq(back.EnergyCost.GetWithModifiers(CostModifiers.All), 0, "reunion makes it free"); Eq(await Dmg(() => Play(back)), 18 + 5 * Foes.Count, "letter grows"); Check(back.Pile?.Type == PileType.Exhaust, "letter exhausts again");
        await Reset(); await Add<Reunion>(PileType.Exhaust); await Play<Reunion>(); Eq(Hand, 0, "reunion with nothing to take");
        // 手牌满时取不回
        await Reset(); await Fill(10, PileType.Hand); await Add<StrikeEntelechia>(PileType.Exhaust); await Choosing(_ => true, async () => { await Battle.Recall(Ctx, Me, 1, Battle.Prompt("TO_RECALL")); }); Eq(Hand, 10, "recall respects hand cap"); Eq(Pile(PileType.Exhaust).Count, 1, "card stays exhausted");
        // 不速之客
        await Reset(); var guest = await Add<UninvitedGuest>(); await Play(guest); for (var i = 0; i < 2; i++) await CardCmd.Exhaust(Ctx, await Add<DefendEntelechia>()); Check(guest.Pile?.Type == PileType.Exhaust, "guest waits at 2"); await CardCmd.Exhaust(Ctx, await Add<DefendEntelechia>()); Check(guest.Pile?.Type == PileType.Hand, "guest at 3");
        await Play(guest); for (var i = 0; i < 2; i++) await CardCmd.Exhaust(Ctx, await Add<DefendEntelechia>()); Check(guest.Pile?.Type == PileType.Exhaust, "guest counter resets");
        await Pace();
        // 整理遗物、打捞、清点
        await Reset(); await Fill(4, PileType.Hand); await Choosing(_ => true, () => Play<SortBelongings>()); Eq(Hand, 1, "sort exhausts 3"); Eq(Me.Creature.Block, 15, "sort block");
        await Reset(); await Fill(4, PileType.Hand); await Choosing(_ => true, () => Play<SortBelongings>(), 0); Eq(Hand, 4, "sort may skip"); Eq(Me.Creature.Block, 0, "sort skip block");
        await Reset(); await Fill(7, PileType.Draw); var look = await Choosing(_ => true, () => Play<SalvageWreckage>()); Eq(look.Options.Count, 3, "salvage looks 3"); Eq(Pile(PileType.Exhaust).Count, 4, "salvage exhausts three and itself"); Eq(Hand, 2, "salvage draws"); Eq(Energy, 5, "salvage costs 1"); await Choosing(_ => true, () => Play<SalvageWreckage>(true), 0); Eq(Energy, 5, "salvage+ is free"); Eq(Hand, 4, "salvage+ draws 2");
        await Reset(3); await Fill(4, PileType.Hand); await Fill(9, PileType.Draw); await Choosing(_ => true, () => Play<CountEachOne>()); Eq(Hand, 2, "count each one"); Eq(Pile(PileType.Exhaust).Count, 2, "count exhausts two, not itself"); Eq(Energy, 5, "count energy"); await Choosing(_ => true, () => Play<CountEachOne>(true)); Eq(Hand, 0, "count+ takes what is left"); Eq(Energy, 7, "count+ pays per card"); await Choosing(_ => true, () => Play<CountEachOne>(true)); Eq(Energy, 7, "count with an empty hand gives nothing");
        // 妥善安置
        await Reset(); await Fill(2, PileType.Discard); await Choosing(_ => true, () => Play<LayToRest>()); Eq(Pile(PileType.Exhaust).Count, 1, "lay to rest"); await Reset(); await Fill(2, PileType.Discard); await Choosing(_ => true, () => Play<LayToRest>(), 0); Eq(Pile(PileType.Exhaust).Count, 0, "lay to rest optional");
        // 如约归来：消耗牌堆里的心烛全部打出，打完还在消耗牌堆；手里的不动
        await Reset(3); for (var i = 0; i < 4; i++) await Add<Candle>(PileType.Exhaust); await Add<Candle>(); await Add<StrikeEntelechia>(PileType.Exhaust); await Bleed(9);
        Eq(await Play<AsPromised>(), 16, "as promised plays 4 candles"); Eq(Trace, 5, "as promised siphons per candle"); Eq(Energy, 1, "as promised costs 2"); Eq(Candles, 1, "candle in hand stays"); Eq(Pile(PileType.Exhaust).Count(c => c is Candle), 4, "candles return to exhaust"); Eq(Me.Creature.Block, 0, "played candles do not burn"); Eq(Pile(PileType.Discard).Count(c => c is AsPromised), 1, "as promised is reusable");
        await Reset(4); await Add<Candle>(PileType.Exhaust); await Add<Candle>(PileType.Exhaust); Eq(await Play<AsPromised>(true), 12, "as promised+ upgrades first"); Eq(await Play<AsPromised>(), 12, "candles stay upgraded"); await Reset(3); Eq(await Play<AsPromised>(), 0, "as promised with no candles");
        await Reset(3); await Power<WhereRosesBloomPower>(2); await Add<Candle>(PileType.Exhaust); await Add<Candle>(PileType.Exhaust); Eq(await Play<AsPromised>(), 8 + 2 * 2 * Foes.Count, "candles bloom roses again");
        // 依次道别：三张免费打出，回到弃牌堆或再次消耗
        await Reset(3); await Fill(3, PileType.Draw); var h1 = await Add<HeavyScythe>(PileType.Exhaust); var h2 = await Add<PassingGlance>(PileType.Exhaust); var h3 = await Add<ScytheSweep>(PileType.Exhaust); await Add<FarewellInTurn>(PileType.Exhaust); await Add<DefendEntelechia>(PileType.Exhaust);
        Eq(await Dmg(async () => pick = await Choosing(_ => true, async () => await Play(await Add<FarewellInTurn>()))), 18 + 7 + 10 * Foes.Count, "farewell in turn"); Eq(pick.Options.Count, 3, "farewell options"); Check(h1.Pile?.Type == PileType.Discard && h2.Pile?.Type == PileType.Discard && h3.Pile?.Type == PileType.Discard, "farewell piles");
        // 斩断因缘
        await Reset(); var sever = await Add<SeverTies>(); Eq(await Dmg(() => CardCmd.Exhaust(Ctx, sever)), 16 * Foes.Count, "sever exhausted");
        // 习惯告别：每回合一次，换回合重置
        await Reset(); await Power<UsedToGoodbyesPower>(); await Fill(9, PileType.Draw); await CardCmd.Exhaust(Ctx, await Add<StrikeEntelechia>()); await CardCmd.Exhaust(Ctx, await Add<StrikeEntelechia>()); Eq(Hand, 1, "used to goodbyes once"); await Fill(9, PileType.Draw); await Choosing(_ => true, NextTurn, 0); Eq(Hand, 5, "goodbyes may skip"); await CardCmd.Exhaust(Ctx, await Add<StrikeEntelechia>()); Eq(Hand, 6, "used to goodbyes resets"); var ex0 = Pile(PileType.Exhaust).Count; await Choosing(_ => true, NextTurn); Eq(Pile(PileType.Exhaust).Count, ex0 + 1, "goodbyes burns one"); Eq(Hand, 5, "goodbyes burns and draws");
        // 回忆不是假的
        await Reset(); await Power<MemoriesAreRealPower>(); var mem = await Add<StrikeEntelechia>(PileType.Exhaust); await Choosing(_ => true, NextTurn); Check(mem.Pile?.Type == PileType.Hand, "memories return");
        Log($"rules farewell done pass={_pass} fail={_fail}");
    }

    static async Task BloodRules()
    {
        await Reset(); await Bleed(10); await Play<SmallSip>(); Eq(Trace, 6, "sip recovers"); Eq(Me.Creature.Block, 8, "sip blocks"); await Reset(); await Play<SmallSip>(); Eq(Me.Creature.Block, 0, "sip needs trace");
        // 滴血不漏
        await Reset(); await Bleed(40); await Play<NotADropSpilled>(); Eq(Trace, 0, "not a drop"); await Reset(); await Fill(9, PileType.Draw); await Bleed(14); await Play<NotADropSpilled>(); Eq(Hand, 4, "not a drop draws"); await Reset(); await Bleed(40); await Play<NotADropSpilled>(); Eq(Me.Creature.CurrentHp, 5000, "not a drop heals");
        // 追血
        await Reset(); await Fill(3, PileType.Draw); await Play<BloodPursuit>(); Eq(Hand, 0, "pursuit no draw"); await Bleed(1); await Play<BloodPursuit>(); Eq(Hand, 1, "pursuit draws"); await Reset(); await Fill(3, PileType.Draw); await Bleed(1); await Play<BloodPursuit>(true); Eq(Hand, 2, "pursuit+ draws 2");
        // 血痂
        await Reset(); await Bleed(7); await Play<Scab>(); Eq(Me.Creature.Block, 13, "scab"); Eq(Trace, 0, "scab removes trace"); Eq(Me.Creature.CurrentHp, 4993, "scab does not heal");
        // 赊血只管本回合；她就是血河一直
        await Reset(); foreach (var e in Foes) await CreatureCmd.Stun(e); await Bleed(5); await Play<BloodOnCredit>(); await NextTurn(); Eq(Trace, 5, "credit keeps"); await Calm(); await NextTurn(); Eq(Trace, 3, "credit expires");
        // 她就是血河：三个回合内不掉血，全部记账，到期还清；期间收回的不用还
        await Reset(); await Play<SheIsTheRiver>(); await Bleed(5); Eq(Me.Creature.CurrentHp, 5000, "river defers bleeding"); Eq(Trace, 5, "river owes"); await Struck(20); Eq(Me.Creature.CurrentHp, 5000, "river defers wounds"); Eq(Trace, 25, "river owes all of it"); await Armor(10); await Struck(12); Eq(Trace, 27, "river after block");
        await Calm(); await NextTurn(); Eq(Trace, 27, "river does not dry"); await Calm(); await NextTurn(); Eq(Me.Creature.CurrentHp, 5000, "river third turn"); await Play<Extract>(); Eq(Trace, 23, "river repaid by siphon"); await Calm(); await NextTurn(); Eq(Me.Creature.CurrentHp, 5000 - 23, "river settles"); Eq(Trace, 0, "river clears"); Eq(Me.Creature.GetPowerAmount<SheIsTheRiverPower>(), 0, "river ends");
        await Reset(); await Bleed(5); Eq(Me.Creature.CurrentHp, 4995, "bleeding is real again");
        // 不否认告别：干涸 4 点以上，也就是回合末还有 7 点血痕
        await Reset(); await Play<GoodbyesMatter>(true); await Fill(9, PileType.Draw); await Calm(); await NextTurn(); Eq(Energy, 3, "goodbyes needs trace"); Eq(Hand, 5, "goodbyes no draw"); await Reset(); await Play<GoodbyesMatter>(true); await Bleed(1); await Fill(9, PileType.Draw); await NextTurn(); Eq(Energy, 4, "goodbyes energy"); Eq(Hand, 6, "goodbyes draw");
        // 血的记忆：每回合第一次收回；没有血痕不触发
        // 血的记忆：自己流 1 点，前 2 次收血各抽 1 张
        await NextTurn(); await Reset(9); await Fill(9, PileType.Draw); await Power<BloodMemoryPower>(2); await Play<StrikeEntelechia>(); Eq(Hand, 0, "memory needs trace"); await Bleed(9); await Play<Candle>(); Eq(Hand, 1, "memory first"); await Play<HeavyScythe>(); Eq(Hand, 2, "memory second, any size"); await Play<Candle>(); Eq(Hand, 2, "memory capped");
        await Reset(); await Power<BloodMemoryPower>(2); await Fill(20, PileType.Draw); await Calm(); await NextTurn(); Eq(Trace, 1, "memory drips"); var m0 = Hand; await Play<StrikeEntelechia>(); Eq(Hand, m0 + 1, "memory works alone"); await CreatureCmd.SetCurrentHp(Me.Creature, 1); await Calm(); await NextTurn(); Eq(Me.Creature.CurrentHp, 1, "memory never kills"); await Reset();
        // 百科：全部可见，但不写进存档
        { var progress = MegaCrit.Sts2.Core.Saves.SaveManager.Instance.Progress; Check(ModelDb.CardPool<EntelechiaCardPool>().AllCards.All(c => progress.DiscoveredCards.Contains(c.Id)), "library shows every card"); var own = ModelDb.CardPool<EntelechiaCardPool>().AllCards.Select(c => c.Id).ToHashSet(); Check(progress.ToSerializable().DiscoveredCards.Count(own.Contains) < own.Count, "library reveal is not saved"); }
        await Calm(); await NextTurn(); await Play<StrikeEntelechia>();
        // 玫瑰色故事：每次命中多收 1
        // 玫瑰色故事：每回合第三张攻击牌给能量，心烛也算
        await NextTurn(); await Reset(3); await Power<RoseColoredTalesPower>(1); await Play<Candle>(); await Play<Candle>(); Eq(Energy, 3, "tales wait"); await Play<Candle>(); Eq(Energy, 4, "tales third attack"); await Play<Candle>(); Eq(Energy, 4, "tales once a turn");
        // 以血代酬：先付血，自己的萃血能收回；0 费不流血；X 费照旧
        await Reset(3); await Play<PayInBlood>(); await Play<HeavyScythe>(); Eq(Energy, 3, "pay in blood energy"); Eq(Trace, 8 - 6, "pay in blood then siphon"); var tr = Trace; await Play<TidyUp>(); Eq(Trace, tr, "free cards cost no blood"); await Play<Twirl>(); Eq(Energy, 0, "x still uses energy");
        await Reset(3); await Play<PayInBlood>(); await Play<PayInBlood>(true); Eq(Me.Creature.GetPowerAmount<PayInBloodPower>(), 3, "pay takes cheaper"); await NextTurn(); await PlayerCmd.SetEnergy(3, Me); await Play<StrikeEntelechia>(); Eq(Energy, 2, "pay ends");
        await NextTurn(); await Reset(3); await Play<PayInBlood>(); var fs = await Add<FallingScythe>(); await Bleed(5); await Play(fs); Eq(Trace, 5 + 8 - 3, "falling scythe discounted in blood");
        // 重盈
        await Reset(); await Bleed(20); await Play<Replenish>(); Eq(Me.Creature.CurrentHp, 5000, "replenish above half"); await Reset(); await CreatureCmd.SetCurrentHp(Me.Creature, 100); await Bleed(20); await Play<Replenish>(true); Eq(Me.Creature.CurrentHp, 112, "replenish+ below half");
        // 山谷
        await Reset(); await Play<ValleyOfRoses>(); await Fill(9, PileType.Draw); await Calm(); await NextTurn(); Eq(Energy, 4, "valley energy"); Eq(Hand, 6, "valley draw"); Eq(Trace, 3, "valley bleeds");
        Log($"rules blood done pass={_pass} fail={_fail}");
    }

    static async Task OtherRules()
    {
        await Reset(); await Fill(6, PileType.Draw); var top = await Add<StrikeEntelechia>(); await Choosing(c => c == top, () => Play<TenMinuteCheckup>()); Eq(Hand, 3, "checkup"); Check(Pile(PileType.Draw).FirstOrDefault() == top, "checkup on top");
        await Reset(3); await Play<DonTheSkin>(); await Play<MissCandler>(); Eq(Energy, 1, "next power is free"); await Play<CandleWax>(); Eq(Energy, 0, "only one power is free");
        await Reset(); await Fill(3, PileType.Hand); await Choosing(_ => true, () => Play<Safehouse>()); await NextTurn(); Eq(Hand, 2 + Math.Min(5, 2), "safehouse retains 2 then draws reshuffled 2");
        await Reset(); await Play<AGoodStory>(); Eq(await Play<CrossedScythes>(), 18, "steps damage per hit"); Eq(Me.Creature.Block, 3, "steps block per hit"); await Play<AGoodStory>(true); Eq(await Play<StrikeEntelechia>(), 9, "steps stack damage"); Eq(Me.Creature.Block, 5, "steps stack block");
        await Reset(); await Play<Wither>(); Eq(Foe.GetPowerAmount<StrengthPower>(), -1, "wither");
        await Reset(); await Play<GentleInterrogation>(); Eq(Foe.GetPowerAmount<WeakPower>(), 1, "weak"); Eq(Foe.GetPowerAmount<VulnerablePower>(), 1, "vulnerable");
        await Reset(); await Play<LayDownTheScythe>(); var s = await Add<StrikeEntelechia>(); Check(!s.CanPlay(), "scythe laid down"); await NextTurn(); Check((await Add<StrikeEntelechia>()).CanPlay(), "scythe back");
        await Reset(); var attacking = Foe.Monster?.IntendsToAttack ?? false; await Play<CeilingAmbush>(); Eq(Me.Creature.Block, attacking ? 10 : 0, $"ambush attacking={attacking}");
        // 久候
        await Reset(); var wait = await Add<LongWait>(); await NextTurn(); Check(wait.Pile?.Type == PileType.Hand, "long wait retained"); await PlayerCmd.SetEnergy(9, Me); await Play<DefendEntelechia>(); await Play<StrikeEntelechia>(); Eq(await Dmg(() => Play(wait)), 14, "long wait grows"); await Play<DefendEntelechia>(); await CardPileCmd.Add(wait, PileType.Hand); Eq(await Dmg(() => Play(wait)), 14, "long wait keeps growth, only grows in hand");
        // 引渡：杀死才回血
        await Reset(); await CreatureCmd.SetCurrentHp(Me.Creature, 100); await Play<FerryAcross>(); Eq(Me.Creature.CurrentHp, 100, "ferry heals only on kill");
        // 另一个名字
        await Reset(); await Add<LightCandles>(); await Choosing(_ => true, () => Play<AnotherName>(true)); var copies = Pile(PileType.Hand).OfType<LightCandles>().ToList(); Eq(copies.Count, 3, "another name+"); Eq(copies.Count(c => c.Keywords.Contains(CardKeyword.Exhaust)), 2, "copies exhaust");
        // 六足形态：每回合 6 下，逐回合变强，算攻击命中
        await NextTurn(); await Reset(); await Play<SixLeggedForm>(); Eq(await Play<StrikeEntelechia>(), 6, "form leaves cards alone"); await Calm(); Eq(await Dmg(NextTurn), 18, "form first strike"); await Calm(); Eq(await Dmg(NextTurn), 24, "form grows"); await Bleed(12); await Calm(); Eq(await Dmg(NextTurn), 30, "form keeps growing"); Eq(Trace, 2, "form recovers one per hit"); Eq(Energy, 3, "form costs nothing later");
        await Reset(); await Play<SixLeggedForm>(true); await Power<StrengthPower>(2); await Calm(); Eq(await Dmg(NextTurn), 36, "form+ uses strength"); await Reset(6); await Play<SixLeggedForm>(); await Play<SixLeggedForm>(true); await Calm(); Eq(await Dmg(NextTurn), 42, "two forms strike apart"); await Calm(); Eq(await Dmg(NextTurn), 54, "two forms grow apart");
        await Reset(); await Play<SixLeggedForm>(); await Play<AGoodStory>(); await Power<ReadyScythePower>(4); await Calm(); Eq(await Dmg(NextTurn), 24, "form blooms, ready scythe waits"); Eq(Me.Creature.Block, 6, "form bloom block"); Eq(await Play<StrikeEntelechia>(), 11, "ready scythe kept for a card");
        await Reset(); await Play<GoodbyesMatter>(); await Bleed(3); await Calm(); await NextTurn(); Eq(Energy, 4, "goodbyes pays on trace"); Eq(Trace, 2, "trace dries a third");
        await NextTurn(); await Reset(9); { var act = await Add<BloodlessDeath>(PileType.Hand); await Play(act); Eq(Trace, 1, "actuality first price"); await CardPileCmd.Add(act, PileType.Hand); await Play(act); Eq(Trace, 1 + 5, "actuality second price"); await CardPileCmd.Add(act, PileType.Hand); await Play(act); Eq(Trace, 1 + 5 + 9, "actuality third price"); Check(act.Pile?.Type == PileType.Exhaust, "actuality exhausts"); }
        // 抽牌与机械足、情报
        await Reset(); await Power<FinePlanningPower>(); await Power<MechanicalLegsPower>(3); await Fill(9, PileType.Draw); await NextTurn(); Eq(Hand, 6, "fine planning"); Eq(Me.Creature.Block, 3, "mechanical legs");
        await Reset(); await Fill(3, PileType.Draw); var key0 = await Add<MissCandler>(PileType.Draw); await Choosing(c => c == key0, () => Play<RoseRiverIntel>()); Check(key0.Pile?.Type == PileType.Hand, "intel fetches"); Eq(Hand, 1, "intel fetches one"); await Reset(); await Play<RoseRiverIntel>(); Eq(Hand, 0, "intel with nothing");
        // 匆匆一面：有牌就取回，没有就抽牌；取回类的牌互相取不回
        await Reset(); await Fill(3, PileType.Draw); await Play<PassingGlance>(); Eq(Hand, 1, "glance draws"); await Reset(); await Fill(3, PileType.Draw); var old = await Add<HeavyScythe>(PileType.Exhaust); await Choosing(c => c == old, () => Play<PassingGlance>()); Check(old.Pile?.Type == PileType.Hand, "glance returns"); Eq(Hand, 1, "glance does not also draw"); Check(!Battle.CanRecall(ModelDb.Card<PassingGlance>()), "glance is not recalled");
        // 吃锻造的牌：升级后不再消耗
        foreach (var (c, name) in new (CardModel, string)[] { (await Add<EveryDropSpeaks>(PileType.Hand, true), "every drop+"), (await Add<Reunion>(PileType.Hand, true), "reunion+"), (await Add<PassingGlance>(PileType.Hand), "glance") }) Check(!c.Keywords.Contains(CardKeyword.Exhaust), name + " stays");
        // 联机牌里单人能打的两张，以及直接套在自己身上的两个能力（真正的联机没测）
        await Reset(); await Play(await Add(ModelDb.Card<CandleForYou>())); Eq(Candles, 2, "candle for you (solo)");
        await Reset(); await Add<HeavyScythe>(PileType.Exhaust); await Play(await Add(ModelDb.Card<HighnessVision>())); Eq(Hand, 1, "highness vision (solo)");
        await Reset(); await Power<HauntingScythePower>(12); Eq(await Dmg(NextTurn), 12 * Foes.Count, "haunting scythe on self"); await Reset(); await Bleed(10); await Power<DanceTogetherPower>(4); Eq(await Play<StrikeEntelechia>(), 10, "dance together on self"); Eq(Trace, 7, "dance together siphon");
        Log($"rules other done pass={_pass} fail={_fail}");
    }

    static async Task RelicRules()
    {
        var chain = Me.Relics.OfType<BareSilverChain>().First();
        // 直接调用钩子；真打赢一场的情形在 Victory 里测
        await Reset(); await Bleed(10); await chain.AfterCombatEnd(null!); Eq(Me.Creature.CurrentHp, 4998, "chain recovers 8"); await Reset(); await chain.AfterCombatEnd(null!); Eq(Me.Creature.CurrentHp, 5000, "chain without trace");
        await RelicCmd.Remove(chain);
        var big = await With<BloodCrystalChain>(); await Reset(); await CreatureCmd.SetCurrentHp(Me.Creature, 100); await Bleed(20); await big.AfterCombatEnd(null!); Eq(Me.Creature.CurrentHp, 106, "crystal chain"); await RelicCmd.Remove(big);
        var brooch = await With<DroneWingBrooch>(); await Reset(1); await Bleed(1); await Bleed(1); Eq(Energy, 2, "brooch once"); await RelicCmd.Remove(brooch);
        var ringr = await With<BrokenRing>(); await Reset(); await Fill(6, PileType.Draw); await CardCmd.Exhaust(Ctx, await Add<StrikeEntelechia>()); await CardCmd.Exhaust(Ctx, await Add<StrikeEntelechia>()); Eq(Hand, 2, "ring once"); await RelicCmd.Remove(ringr);
        var rose = await With<GaulishRoseCandle>(); await Reset(); await Play<Candle>(); await CardCmd.Exhaust(Ctx, await Add<StrikeEntelechia>()); Eq(Me.Creature.Block, 1, "rose candle"); await RelicCmd.Remove(rose);
        var vial = await With<BloodVial>(); await Reset(); await Fill(6, PileType.Draw); await Bleed(20); await Play<RoseShadow>(); await Play<Extract>(); Eq(Hand, 1, "vial once per turn"); await RelicCmd.Remove(vial);
        var key = await With<SafehouseKey>(); await Reset(); await Add<StrikeEntelechia>(PileType.Exhaust); await Choosing(_ => true, () => Play<Reunion>()); Eq(Me.Creature.Block, 3, "key"); await RelicCmd.Remove(key);
        var pact = await With<TornContract>(); await NextTurn(); await Reset(); Eq(await Play<RoseShadow>(), 10, "contract 2 hits"); Eq(await Play<StrikeEntelechia>(), 6 + 4 * Foes.Count, "contract 3rd hit"); Eq(await Play<CrossedScythes>(), 15, "contract once"); await RelicCmd.Remove(pact);
        var snuffer = await With<OldCandleSnuffer>(); await Reset(); await NextTurn(); Eq(Candles, 0, "snuffer only turn 1"); await RelicCmd.Remove(snuffer);
        // 药水
        async Task Use<T>() where T : PotionModel { var q = ModelDb.Potion<T>().ToMutable(); Me.AddPotionInternal(q); await q.OnUseWrapper(Ctx, Me.Creature); }
        await Reset(); await Bleed(30); await Use<CrystalBottle>(); Eq(Me.Creature.CurrentHp, 5000, "crystal bottle"); Eq(Me.Creature.Block, 10, "crystal bottle block");
        await Reset(); await Use<HandfulOfFlames>(); Eq(Candles, 3, "handful of flames");
        await Reset(0); var gone = await Add<HeavyScythe>(PileType.Exhaust); await Choosing(_ => true, Use<UnsentLetter>); Check(gone.Pile?.Type == PileType.Hand && gone.CanPlay(), "unsent letter free");
        Log($"rules relics done pass={_pass} fail={_fail}");
    }

    static async Task Ending()
    {
        await Task.Yield();
        var set = ((MegaCrit.Sts2.Core.Models.Events.TheArchitect)ModelDb.Event<MegaCrit.Sts2.Core.Models.Events.TheArchitect>().ToMutable()).DialogueSet;
        for (var wins = 0; wins < 8; wins++) { var d = set.GetValidDialogues(Me.Character.Id, wins, wins, false).ToList(); Check(d.Count > 0 && d.All(x => x.Lines.Count > 0), "architect dialogue at wins=" + wins); }
    }

    // ── 截图 ──
    static async Task Look()
    {
        await Reset(3); await Bleed(6); await Power<CandleWaxPower>(1); await Power<WhirlingScythesPower>(); await Power<DeeperTheDancePower>(); await Power<GoodbyesMatterPower>();
        foreach (var c in new CardModel[] { ModelDb.Card<Candle>(), ModelDb.Card<Extract>(), ModelDb.Card<RiverOfBlood>(), ModelDb.Card<Scab>(), ModelDb.Card<ScatteredPetals>(), ModelDb.Card<FallingScythe>(), ModelDb.Card<LastLetter>() }) await Add(c);
        await Task.Delay(1500); Shot("hand");
        var pool = ModelDb.CardPool<EntelechiaCardPool>().AllCards.Append(ModelDb.Card<Candle>()).ToList();
        for (var page = 0; page * 18 < pool.Count; page++)
        {
            var grid = new Control { ZIndex = 100 }; ((SceneTree)Engine.GetMainLoop()).Root.AddChild(grid);
            grid.AddChild(new ColorRect { Color = Colors.DarkSlateGray, Size = new Vector2(1920, 1080) });
            foreach (var (c, i) in pool.Skip(page * 18).Take(18).Select((c, i) => (c, i)))
            {
                var n = MegaCrit.Sts2.Core.Nodes.Cards.NCard.Create(c.ToMutable())!; grid.AddChild(n); n.Scale = Vector2.One * .82f; n.Position = new Vector2(165 + i % 6 * 318, 185 + i / 6 * 358);
                n.UpdateVisuals(PileType.None, CardPreviewMode.Normal);
            }
            await Task.Delay(700); Shot("cards" + page); grid.QueueFree(); await Task.Delay(50);
        }
        // 真正的百科界面
        var book = MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary.NCardLibrary.Create()!; book.ZIndex = 100; ((SceneTree)Engine.GetMainLoop()).Root.AddChild(book);
        book.Initialize(Me.RunState); book.Visible = true; book.OnSubmenuOpened(); await Task.Delay(2500); Shot("library"); book.QueueFree();
    }

    // ── 模型：每个触发都放得出来，放完回到待机；营火、商店各截一张 ──
    /// 两个库的设置页都要有这一项，改了要马上生效、要存盘。
    static async Task SettingsPages()
    {
        await Task.Delay(1500); var stack = NGame.Instance!.MainMenu!.SubmenuStack; var config = BaseLib.Config.ModConfigRegistry.Get("Entelechia");
        Check(config != null, "BaseLib has the setting"); var file = Path.Combine(OS.GetUserDataDir(), "mod_configs", "Entelechia.cfg");
        foreach (var style in new[] { FigureStyle.Chibi, FigureStyle.Arknights }) { Settings.Figure = style; config!.Save(); Check(File.ReadAllText(file).Contains(style.ToString()), "saves " + style); }
        await File.WriteAllTextAsync(file, "{\"Figure\":\"Chibi\"}"); config!.Load(); Check(Settings.Figure == FigureStyle.Chibi && EntelechiaFigure.IsChibi, "loads from disk"); await File.WriteAllTextAsync(file, "{\"Figure\":\"nonsense\"}"); config.Load(); Log("rules bad value falls back to " + Settings.Figure);
        await File.WriteAllTextAsync(file, "{\"Effects\":\"False\",\"EffectVolume\":\"35\"}"); config.Load(); Check(!Settings.Effects && Settings.EffectVolume == 35, "effect settings load from disk");
        Settings.Effects = true; Settings.EffectVolume = 80; Settings.Figure = FigureStyle.Arknights; config.Save(); Check(File.ReadAllText(file) is var saved && saved.Contains("\"Effects\": \"True\"") && saved.Contains("\"EffectVolume\": \"80\""), "effect settings are saved");
        AccessTools.Property(AccessTools.TypeByName("BaseLib.Config.BaseLibConfig"), "LastModConfigModId").SetValue(null, "Entelechia");
        stack.PushSubmenuType<BaseLib.Config.UI.NModConfigSubmenu>(); await Task.Delay(2000); Shot("settings_baselib");
        {
            // 点一下 BaseLib 页面上的动效开关：值要变，音量那行跟着藏起来
            var rows = ((SceneTree)Engine.GetMainLoop()).Root.FindChildren("*", "", true, false).OfType<Control>().Where(c => c.IsVisibleInTree()).ToList(); var tick = rows.OfType<BaseLib.Config.UI.NConfigTickbox>().ToList(); var slide = rows.OfType<BaseLib.Config.UI.NConfigSlider>().ToList();
            Check(tick.Count == 1 && slide.Count == 1, $"BaseLib shows the switch and the volume: {tick.Count}, {slide.Count}");
            if (tick.Count == 1 && slide.Count == 1) foreach (var on in new[] { false, true })
            {
                AccessTools.Method(typeof(BaseLib.Config.UI.NConfigTickbox), "OnRelease").Invoke(tick[0], []); await Task.Delay(400); Check(Settings.Effects == on, "BaseLib tickbox sets effects to " + on); Check(slide[0].IsVisibleInTree() == on, "volume row visible: " + on); if (!on) Shot("settings_baselib_off");
            }
        }
        stack.Pop(); await Task.Delay(800);

        var type = AccessTools.TypeByName("STS2RitsuLib.Settings.RitsuModSettingsSubmenu"); if (type == null) { Check(false, "RitsuLib is not loaded"); return; }
        var page = (Node)AccessTools.Method(stack.GetType(), "PushSubmenuType", [typeof(Type)])!.Invoke(stack, [type])!; await Task.Delay(1500);
        AccessTools.Method(type, "SelectMod").Invoke(page, ["Entelechia", "baselib"]); await Task.Delay(2500); Shot("settings_ritsulib");
        var args = new object?[] { "Entelechia", "baselib", null }; Check((bool)AccessTools.Method(AccessTools.TypeByName("STS2RitsuLib.Settings.ModSettingsRegistry"), "TryGetPage").Invoke(null, args)!, "RitsuLib has the setting");
        // 按一下它的右箭头，确认真的改到了我们的值
        var next = page.FindChildren("*", "", true, false).OfType<Control>().Where(c => c.IsVisibleInTree() && c.GetType().Name.StartsWith("ModSettingsChoiceControl")).ToList(); Log("rules RitsuLib choice controls " + next.Count);
        foreach (var c in next.Take(1)) foreach (var want in new[] { FigureStyle.Chibi, FigureStyle.Arknights })
        {
            var button = (Node)AccessTools.Field(c.GetType(), "_nextButton").GetValue(c)!; button.EmitSignal(BaseButton.SignalName.Pressed); await Task.Delay(600);
            Check(Settings.Figure == want, "RitsuLib button switches to " + want); if (want == FigureStyle.Chibi) { Shot("settings_ritsulib"); await Task.Delay(1500); Check(File.ReadAllText(file).Contains("Chibi"), "RitsuLib saves to the same file"); }
        }
        Check(next.Count == (Settings.HasArknights ? 1 : 0), "RitsuLib shows the figure only when there is a choice: " + next.Count);
        var kinds = page.FindChildren("*", "", true, false).OfType<Control>().Where(c => c.IsVisibleInTree() && c.GetType().Name.StartsWith("ModSettings")).Select(c => c.GetType().Name).Distinct(); Log("rules RitsuLib controls " + string.Join(",", kinds));
        var toggles = page.FindChildren("*", "", true, false).OfType<Control>().Where(c => c.IsVisibleInTree() && c.GetType().Name.StartsWith("ModSettingsToggle")).ToList(); Check(toggles.Count == 1, "RitsuLib shows one switch: " + toggles.Count);
        if (toggles.FirstOrDefault() is BaseButton press) foreach (var on in new[] { false, true }) { press.EmitSignal(BaseButton.SignalName.Pressed); await Task.Delay(600); Check(Settings.Effects == on, "RitsuLib switch sets effects to " + on); if (!on) Shot("settings_ritsulib_off"); }
    }

    // ── 动效开关：开着时用自己的，关掉时回到游戏自带的；战斗中途反复开关，不残留、不重影 ──
    static readonly List<string> Native = [];
    [HarmonyPatch(typeof(VfxCmd), nameof(VfxCmd.PlayOnCreatureCenter))]
    static class NativeVfx { static void Postfix(string path, bool __runOriginal) { if (__runOriginal) Native.Add(path[(path.LastIndexOf('/') + 1)..]); } }

    static async Task EffectSwitch()
    {
        Engine.TimeScale = 1; var room = MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance!; var most = 0; void Watch() => most = Math.Max(most, EntelechiaFX.Stage.Playing); ((SceneTree)Engine.GetMainLoop()).ProcessFrame += Watch;
        int Nodes() => room.CombatVfxContainer.GetChildCount() + room.BackCombatVfxContainer.GetChildCount();
        async Task<(string[] Seen, int Most)> See(Func<Task> act) { await Task.Delay(1500); Native.Clear(); most = 0; await act(); await Task.Delay(300); return ([.. Native], most); }
        // 每个补丁类都真的挂上了，玩法和动效各归各的
        var hooked = Harmony.GetAllPatchedMethods().Select(Harmony.GetPatchInfo).SelectMany(p => p.Prefixes.Concat(p.Postfixes).Concat(p.Transpilers).Concat(p.Finalizers)).ToLookup(p => p.owner, p => p.PatchMethod.DeclaringType);
        foreach (var (fx, owner) in new[] { (false, "entelechia"), (true, "entelechia.fx") }) { var all = Entelechia.Main.Patches(fx).ToList(); var missing = all.Except(hooked[owner]).ToList(); Log($"rules patches {owner}: {all.Count}"); Check(all.Count > 5 && missing.Count == 0, $"{owner} not hooked: {string.Join(",", missing)}"); }
        foreach (var on in new[] { true, false, true })
        {
            Settings.Effects = on; var tag = on ? "effects on: " : "effects off: ";
            async Task Expect(string what, string native, Func<Task> act)
            {
                var (seen, n) = await See(act); Log($"rules {tag}{what}: native [{string.Join(",", seen)}], ours {n}");
                Check(seen.Contains(native) == !on, $"{tag}{what} native {native}"); Check(on ? n > 0 : n == 0, $"{tag}{what} ours {n}");
            }
            await Reset(); await Expect("strike", "vfx_attack_slash", async () => await Play<StrikeEntelechia>());
            await Reset(); await Expect("bleed", "vfx_bloody_impact", () => Bleed(4));
            await Reset(); var candle = (Candle)await Add<Candle>(); await Expect("burn", "vfx_attack_blunt", () => candle.Burn(Ctx));
            await Reset(); var form = await Power<SixLeggedFormPower>(5); await Expect("six legs", "vfx_attack_slash", () => form.AfterPlayerTurnStart(Ctx, Me));
            await Reset(); var sever = await Add<SeverTies>(); await Expect("sever ties", "vfx_bloody_impact", () => CardCmd.Exhaust(Ctx, sever));
        }
        // 身上挂满常驻动效时反复开关
        await Reset(); Settings.Effects = true; await Bleed(12); await Candle.Give(Me, 4); await Power<SixLeggedFormPower>(5); await Power<SheIsTheRiverPower>(3); await Task.Delay(2500);
        var (live, nodes) = (EntelechiaFX.Stage.Playing, Nodes()); Shot("fx_on"); Check(live >= 2, "aura is up");
        for (var i = 0; i < 6; i++)
        {
            Settings.Effects = false; await Task.Delay(i % 2 == 0 ? 60 : 500); Check(EntelechiaFX.Stage.Playing == 0, "nothing playing after switching off"); if (i == 1) { Log($"rules nodes {nodes} -> {Nodes()}"); Check(Nodes() <= nodes - live, "no leftover nodes"); Shot("fx_off"); }
            Settings.Effects = true; await Task.Delay(i % 2 == 0 ? 60 : 500);
        }
        await Task.Delay(2500); Log($"rules after toggling: live {live} -> {EntelechiaFX.Stage.Playing}, nodes {nodes} -> {Nodes()}"); Check(EntelechiaFX.Stage.Playing == live && Nodes() == nodes, "same effects after toggling"); Shot("fx_again");
        // 打到一半关掉、再打开，结算照常
        await Reset(); var hurt = await Dmg(async () => { var c = await Add<CrimsonConvergence>(); var t = Play(c); await Task.Delay(500); Settings.Effects = false; await Task.Delay(300); Settings.Effects = true; await t; }); Check(hurt > 0, "card resolves while toggling"); await Task.Delay(2500); Check(EntelechiaFX.Stage.Playing <= 2, "nothing stuck: " + EntelechiaFX.Stage.Playing);
    }

    static async Task ModelShots()
    {
        var node = MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance!.GetCreatureNode(Me.Creature)!; var sprite = node.Visuals.GetNode<AnimatedSprite2D>("%Visuals"); Engine.TimeScale = 1; var chibi = Mode == "chibi"; Check(EntelechiaFigure.IsChibi == chibi, "figure style");
        if (!chibi && EntelechiaFigure.IsChibi == false)
        {
            // 战斗中途换外观：马上生效，换回来也一样
            var before = EntelechiaFigure.Waist(sprite); Settings.Figure = FigureStyle.Chibi; await Task.Delay(300); Shot("m_switched"); var after = EntelechiaFigure.Waist(sprite); Settings.Figure = FigureStyle.Arknights; await Task.Delay(300);
            Log($"rules waist arknights {before}, chibi {after}"); Check(before is { Y: < -60 and > -200 } && after is { Y: < -60 and > -200 } && before != after, "waist in both styles");
        }
        Check(sprite.Animation == "Idle" && sprite.IsPlaying(), "idle plays"); Shot("m_idle");
        {
            int draws = 0, frames = 0; void D() => draws++; void F() => frames++;
            sprite.Draw += D; sprite.GetTree().ProcessFrame += F; var sw = System.Diagnostics.Stopwatch.StartNew(); await Task.Delay(3000); var sec = sw.Elapsed.TotalSeconds; sprite.Draw -= D; sprite.GetTree().ProcessFrame -= F;
            GD.Print($"[EN] model redraws {draws / sec:F0}/s, game frames {frames / sec:F0}/s, vsync {DisplayServer.WindowGetVsyncMode()}, max {Engine.MaxFps}"); Check(draws >= frames * .95, "model redraws every frame");
        }
        foreach (var t in new[] { "Attack", "Cast", "PowerUp", "Hit" })
        {
            await CreatureCmd.TriggerAnim(Me.Creature, t, 0f); await Task.Delay(t == "Hit" ? 150 : t == "Attack" ? 220 : 450); Check(sprite.Animation == t, "plays " + t); Shot("m_" + t); await Task.Delay(1500); Check(sprite.Animation == "Idle", "back to idle after " + t);
        }
        await Reset(); await Play<HeavyScythe>(); await Task.Delay(1500);
        node.SetAnimationTrigger("Dead"); await Task.Delay(1500); Check(sprite.Animation == "Die" && !sprite.IsPlaying(), "death pose holds"); Shot("m_Die");
        node.SetAnimationTrigger("Idle"); await Task.Delay(200);
        // 游戏设置里的每一档帧数：每帧都重画，动作快慢不变
        {
            var (max, vsync) = (Engine.MaxFps, DisplayServer.WindowGetVsyncMode()); DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); var tree = sprite.GetTree();
            foreach (var fps in new[] { 24, 30, 59, 60, 75, 90, 120, 144, 165, 240, 360, 500, 0 })
            {
                Engine.MaxFps = fps; await Task.Delay(200); int draws = 0, frames = 0; double played = 0; var n = sprite.SpriteFrames.GetFrameCount("Idle"); double At() => sprite.Frame + sprite.FrameProgress; var last = At();
                void D() => draws++; void F() { frames++; var now = At(); played += (now - last + n) % n; last = now; }
                sprite.Draw += D; tree.ProcessFrame += F; var sw = System.Diagnostics.Stopwatch.StartNew(); await Task.Delay(1200); var sec = sw.Elapsed.TotalSeconds; sprite.Draw -= D; tree.ProcessFrame -= F;
                Log($"rules fps limit {fps}: game {frames / sec:F0}/s, model {draws / sec:F0}/s, speed {played / 30 / sec:F2}"); Check(draws >= frames * .95, $"redraws every frame at {fps}"); Check(Math.Abs(played / 30 / sec - 1) < .06, $"same speed at {fps}: {played / 30 / sec:F2}");
            }
            Engine.MaxFps = max; DisplayServer.WindowSetVsyncMode(vsync);
        }
        var run = RunManager.Instance.DebugOnlyGetState()!; AnimatedSprite2D? Doll(string name) => ((SceneTree)Engine.GetMainLoop()).Root.FindChildren("*", "AnimatedSprite2D", true, false).OfType<AnimatedSprite2D>().LastOrDefault(s => s.Animation == name && s.IsVisibleInTree());
        for (var act = 0; act < 3; act++)
        {
            run.CurrentActIndex = act; _ = RunManager.Instance.EnterRoomDebug(MegaCrit.Sts2.Core.Rooms.RoomType.RestSite); await Task.Delay(3000); Shot("m_Rest" + act); Check(Doll("Sit")?.IsPlaying() == true, "sits at the campfire, act " + act);
        }
        {
            // 联机的四个位置
            var room = MegaCrit.Sts2.Core.Nodes.Rooms.NRestSiteRoom.Instance!;
            for (var k = 1; k < 4; k++) { var c = MegaCrit.Sts2.Core.Nodes.RestSite.NRestSiteCharacter.Create(Me, k); room.GetNode("BgContainer/Character_" + (k + 1)).AddChild(c); c.Position = Vector2.Zero; if (k % 2 == 1) c.FlipX(); }
            await Task.Delay(800); Shot("m_Rest_coop");
        }
        run.CurrentActIndex = 0; _ = RunManager.Instance.EnterRoomDebug(MegaCrit.Sts2.Core.Rooms.RoomType.Shop); await Task.Delay(3000); Shot("m_Shop"); var shop = Doll("Browse"); Check(shop?.IsPlaying() == true, "browses the shop");
        if (shop != null) { shop.Frame = (int)(9.6 * 30); await Task.Delay(100); Shot("m_Shop_bat"); shop.Frame = (int)((19.67 + 5.5) * 30); await Task.Delay(100); Shot("m_Shop_clothes"); shop.Frame = shop.SpriteFrames.GetFrameCount("Browse") - 5; await Task.Delay(600); Check(shop.Animation == "Browse" && shop.Frame < 60 && shop.IsPlaying(), "shop loop wraps"); }
    }

    // ── 真的打赢一场：引渡斩杀回血 + 空银链收痕 ──
    static async Task Victory()
    {
        await Reset(); await CreatureCmd.SetCurrentHp(Me.Creature, 100); await Bleed(30);
        foreach (var e in Foes) await CreatureCmd.SetCurrentHp(e, 1);
        var n = Foes.Count; Eq(Trace, 30, "trace before victory"); var card = await Add<FerryAcross>(); card.TryManualPlay(null);
        await Until(() => !CombatManager.Instance.IsInProgress, 20); await Task.Delay(2500);
        // 70 + 命中各收 1 + 每杀一名回 4 + 空银链 8；最后一击结束战斗时命中收血可能不再结算
        var hp = Me.Creature.CurrentHp; Log($"victory hp={hp} foes={n}"); Check(hp >= 70 + 4 * n + 8 && hp <= 70 + 5 * n + 8, $"victory healing hp={hp}");
    }

    // ── 在商店、营火、事件里放弃本局：结算画面要正常出现，小人要倒下 ──
    static async Task Over()
    {
        var room = Enum.Parse<MegaCrit.Sts2.Core.Rooms.RoomType>(OS.GetCmdlineArgs().First(a => a.StartsWith("--en-room=")).Split('=')[1]);
        Engine.TimeScale = 1; _ = RunManager.Instance.EnterRoomDebug(room); await Task.Delay(4000);
        RunManager.Instance.Abandon(); await Task.Delay(5000); Shot("over_" + room);
        var screen = MegaCrit.Sts2.Core.Nodes.Screens.Overlays.NOverlayStack.Instance?.Peek() as Node;
        Check(screen is MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen.NGameOverScreen, "game over screen shows, got " + screen);
        Check(screen != null && screen.FindChildren("*", "AnimatedSprite2D", true, false).OfType<AnimatedSprite2D>().Any(s => s.Animation == "Die" && s.IsVisibleInTree()), "model falls on game over");
        Check(screen != null && screen.FindChildren("*", "", true, false).OfType<MegaCrit.Sts2.Core.Nodes.GodotExtensions.NClickableControl>().Any(b => b.Name.ToString().Contains("Continue") && b.IsEnabled), "continue button works");
    }

    // ── 覆盖：每张牌×升级，手牌/各牌堆有东西时都能打完，不卡死 ──
    static async Task Cover()
    {
        foreach (var c in Solo.Append(ModelDb.Card<Candle>()))
            foreach (var up in new[] { false, true })
            {
                if (up && c.MaxUpgradeLevel == 0) continue;
                await Reset(); await Bleed(6); await Add<StrikeEntelechia>(); await Add<Candle>(); await Fill(4, PileType.Draw); await Add<Extract>(PileType.Discard); await Add<LastLetter>(PileType.Exhaust); await Add<RoseShadow>(PileType.Exhaust);
                await Play(await Add(c, PileType.Hand, up)); Check(CombatManager.Instance.IsInProgress, "combat alive " + c.Id.Entry);
                if (c.Type == CardType.Power) await NextTurn();
            }
        Log("cover done");
    }
}
