using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Entelechia.Core;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using HarmonyLib;

namespace EntelechiaTests;

/// 战斗擂台：用真实规则打指定牌组对指定敌人，AI 对所有角色一视同仁（只看牌面文字和敌人意图）。
public static partial class Harness
{
    sealed record Job(string id, string[] deck, string enc, string seed, int tries, double g = 0, double u = 0);
    const int Hp = 500;   // 给足血，量“掉多少”，不会中途死

    static async Task Arena()
    {
        Godot.Engine.MaxFps = 0; Godot.Engine.TimeScale = 50;
        var jobs = JsonSerializer.Deserialize<List<Job>>(File.ReadAllText(CommandLineHelper.GetValue("en-jobs")!))!;
        var run = RunManager.Instance.DebugOnlyGetState()!;
        AccessTools.Field(typeof(RunState), "<AscensionLevel>k__BackingField").SetValue(run, 10);
        var am = AccessTools.GetDeclaredProperties(typeof(RunManager)).FirstOrDefault(p => p.PropertyType.Name == "AscensionManager");
        am?.SetValue(RunManager.Instance, Activator.CreateInstance(am.PropertyType, 10));
        Log("ARENA start ascension=" + AscensionHelper.HasAscension((MegaCrit.Sts2.Core.Entities.Ascension.AscensionLevel)10));
        using var _ = CardSelectCmd.PushSelector(new Chooser());
        foreach (var r in Me.Relics.ToList()) await RelicCmd.Remove(r);
        foreach (var r in Me.Character.StartingRelics) await RelicCmd.Obtain(r.ToMutable(), Me);
        foreach (var j in jobs)
        {
            var tries = new List<object>(); var sw = Stopwatch.StartNew(); string? err = null;
            for (var k = 0; k < j.tries && err == null; k++)
                try { tries.Add(await Fight(j, k)); } catch (Exception e) { err = e.ToString(); }
            Log("ARENA " + JsonSerializer.Serialize(new { j.id, j.enc, j.seed, ms = sw.ElapsedMilliseconds, tries, err }));
        }
        Check(true, "arena");
    }

    static async Task<object> Fight(Job j, int k)
    {
        var run = RunManager.Instance.DebugOnlyGetState()!;
        var rngs = (Dictionary<RunRngType, Rng>)AccessTools.Field(typeof(RunRngSet), "_rngs").GetValue(run.Rng)!;
        var fresh = (Dictionary<RunRngType, Rng>)AccessTools.Field(typeof(RunRngSet), "_rngs").GetValue(new RunRngSet(j.seed))!;
        foreach (var (t, r) in fresh) rngs[t] = r;
        await CardPileCmd.RemoveFromDeck(Me.Deck.Cards.ToList(), false);
        foreach (var d in j.deck.SelectMany(d => d == "START" ? Me.Character.StartingDeck.Select(c => c.Id.Entry).Append("ASCENDERS_BANE") : [d]))
        {
            var c = run.CreateCard(ModelDb.AllCards.First(x => x.Id.Entry == d.TrimEnd('+')), Me);
            if (d.EndsWith('+')) CardCmd.Upgrade(c, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.None);
            await CardPileCmd.Add(c, PileType.Deck);
        }
        await CreatureCmd.SetMaxAndCurrentHp(Me.Creature, Hp);
        var enc = ModelDb.AllEncounters.First(e => e.Id.Entry == j.enc).ToMutable();
        AccessTools.Field(typeof(EncounterModel), "_rng").SetValue(enc, new Rng(StringHelper.GetDeterministicHashCode(j.seed + j.enc)));
        await RunManager.Instance.EnterRoomDebug(RoomType.Monster, MapPointType.Unassigned, enc, false);
        await Ready(0);
        var ai = new Ai(new System.Random(k * 7919), k, j.g > 0 ? j.g : 1.2, j.u > 0 ? j.u : 1); var turn = 0; var plays = 0;
        while (CombatManager.Instance.IsInProgress && turn < 30 && Me.Creature.CurrentHp > 0)
        {
            turn = Me.PlayerCombatState!.TurnNumber; var bad = new HashSet<CardModel>();
            for (var n = 0; n < 60 && Live(turn); n++)
            {
                var (card, target) = ai.Pick(bad); if (card == null) break;
                if (!card.TryManualPlay(target)) { bad.Add(card); continue; }
                plays++; var before = card.Pile; await Idle();
                if (card.Pile?.Type == PileType.Hand && before == card.Pile) bad.Add(card);
            }
            if (!Live(turn)) { await Idle(); if (!CombatManager.Instance.IsInProgress) break; if (Me.PlayerCombatState!.TurnNumber == turn) { await Ready(turn); continue; } }
            PlayerCmd.EndTurn(Me, false); await Ready(turn);
        }
        for (var i = 0; i < 50 && CombatManager.Instance.IsInProgress && turn < 30; i++) await Task.Delay(2);
        var won = !CombatManager.Instance.IsInProgress;
        return new { loss = Hp - Me.Creature.CurrentHp, turn, plays, won };
    }
    static bool Live(int turn) => CombatManager.Instance.IsInProgress && Me.PlayerCombatState is { Phase: PlayerTurnPhase.Play } s && s.TurnNumber == turn && Foes.Count > 0;
    static async Task Idle() { var sw = Stopwatch.StartNew(); do await Task.Delay(1); while (RunManager.Instance.ActionExecutor.IsRunning && sw.ElapsedMilliseconds < 8000); }
    /// 等到新的回合可以出牌，或战斗结束
    static async Task Ready(int after)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 15000)
        {
            if (after > 0 && !CombatManager.Instance.IsInProgress) return;
            if (CombatManager.Instance.IsInProgress && Me.PlayerCombatState is { Phase: PlayerTurnPhase.Play } s && s.TurnNumber > after && !RunManager.Instance.ActionExecutor.IsRunning) return;
            await Task.Delay(1);
        }
        throw new Exception($"no playable turn after {after}, phase={Me.PlayerCombatState?.Phase} n={Me.PlayerCombatState?.TurnNumber}");
    }

    /// 从手牌选（多半是弃、消耗）时挑最差的，从别处选时挑最好的
    sealed class Chooser : ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options, int min, int max)
        {
            var o = options.ToList(); var hand = o.Count > 0 && o.All(c => c.Pile?.Type == PileType.Hand);
            var ai = new Ai(new System.Random(1), 0); var s = o.OrderBy(c => (hand ? 1 : -1) * ai.Worth(c)).ToList();
            var n = hand ? Math.Max(min, max < 99 ? Math.Min(max, s.Count(c => ai.Worth(c) < 4)) : 0) : max;
            return Task.FromResult<IEnumerable<CardModel>>(s.Take(Math.Clamp(n, min, Math.Max(min, max))).ToList());
        }
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> o, IReadOnlyList<CardRewardAlternative> a) => throw new NotSupportedException();
    }

    sealed class Ai(System.Random rng, int k, double g = 1.1, double u = 1)
    {
        // 第 0 次按默认，之后每次换一种偏好并加噪声
        readonly double _guard = g * (k == 0 ? 1 : .75 + rng.NextDouble() * .6), _setup = u * (k == 0 ? 1 : .6 + rng.NextDouble()), _noise = k == 0 ? 0 : .12;
        static readonly Regex Rx = new(@"造成(\d+)点伤害(?:(\d+|X)次)?"), Clause = new(@"[。\n]");
        static double N(string c, string rx) { var m = Regex.Match(c, rx); return !m.Success ? 0 : m.Groups.Count > 1 && double.TryParse(m.Groups[1].Value, out var v) ? v : 1; }
        static string Text(CardModel c, Creature? t) { var s = c.GetDescriptionForPile(PileType.Hand, t); s = Regex.Replace(s, @"\[img\][^\[]*energy[^\[]*\[/img\]", "E"); s = Regex.Replace(s, @"\[[^\]]*\]", "").Replace(" ", ""); return Regex.Replace(s, @"(\d)E", m => new string('E', m.Groups[1].Value[0] - '0')); }
        static int Cost(CardModel c) => c.EnergyCost.CostsX ? Energy : Math.Max(0, c.EnergyCost.GetWithModifiers(CostModifiers.All));
        static double Threat(Creature e) => e.Monster?.NextMove.Intents.OfType<AttackIntent>().Sum(i => (double)i.GetTotalDamage([Me.Creature], e)) ?? 0;

        public (CardModel?, Creature?) Pick(HashSet<CardModel> bad)
        {
            (CardModel?, Creature?) best = (null, null); var top = .5;
            foreach (var c in Pile(PileType.Hand).Where(c => !bad.Contains(c) && c.CanPlay()))
                foreach (var t in c.TargetType == TargetType.AnyEnemy ? Foes.Cast<Creature?>() : [null])
                {
                    var v = Value(c, t); if (v <= .5) continue;
                    v = v / (Cost(c) + .4) * Math.Exp(_noise * (rng.NextDouble() + rng.NextDouble() - 1) * 2);
                    if (v > top) { top = v; best = (c, t); }
                }
            return best;
        }
        public double Worth(CardModel c) => c.Type is CardType.Curse or CardType.Status ? -5 : Value(c, Foes.FirstOrDefault());

        double Value(CardModel c, Creature? target)
        {
            var foes = Foes; var need = Math.Max(0, foes.Sum(Threat) - Me.Creature.Block); var hand = Pile(PileType.Hand); var x = Energy; double v = 0; var hits = 0.0;
            var left = foes.Sum(f => f.CurrentHp);
            foreach (var cl in Clause.Split(Text(c, target)))
            {
                if (cl.Length == 0) continue; double p = 0; var known = false;
                var when = c.Type == CardType.Power || Regex.IsMatch(cl, "每当|每回合|回合开始|回合结束|下一|下个|下回合"); // 以后才兑现
                var m = Rx.Match(cl);
                if (m.Success && !when)
                {
                    var n = m.Groups[2].Value switch { "" => 1.0, "X" => x, var s => double.Parse(s) }; var d = double.Parse(m.Groups[1].Value) * n; hits += n; known = true;
                    foreach (var f in cl.Contains("所有敌人") ? foes : target != null ? [target] : foes.Take(1))
                    { var hp = f.CurrentHp + f.Block; p += Math.Min(d, hp); if (d >= hp) p += 4 + Math.Min(need, Threat(f)) * _guard; }
                }
                else if (!when)
                {
                    var b = N(cl, @"获得(\d+)点格挡"); if (b > 0) { p += Math.Min(b, need) * _guard + Math.Max(0, b - need) * .1; known = true; }
                    var lose = N(cl, @"敌人失去(\d+)点生命"); if (lose > 0) { p += lose; known = true; }
                }
                if (!when)
                {
                    var room = 10 - hand.Count; var dr = N(cl, @"抽(\d+)张牌"); if (dr > 0) { p += Math.Min(dr, room) * 3; known = true; }
                    var e = Regex.Match(cl, "获得(E+)"); if (e.Success) { p += hand.Where(h => h != c).Sum(Cost) > Energy - Cost(c) ? e.Groups[1].Length * 6 : 0; known = true; }
                    var bl = N(cl, @"流血(\d+)") + N(cl, @"^失去(\d+)点生命"); if (bl > 0) { p -= bl * .6; known = true; }
                    var de = N(cl, @"(\d+)层(?:虚弱|易伤|中毒|脆弱|灾厄)"); if (de > 0) { p += Math.Min(de, 4) * (left > 25 ? 3 : 1); known = true; }
                    var ad = N(cl, @"将(\d+)张.{1,6}(?:加入|放入|添加)"); if (ad > 0) { p += ad * 3.5; known = true; }
                    if (Regex.IsMatch(cl, "每张心烛燃烧")) { p += Candles * 3; known = true; }
                }
                if (Regex.IsMatch(cl, "^(消耗|保留|固有|虚无)$")) known = true;
                if (!known) p += when ? 0 : 2.5;
                v += p;
            }
            if (c.Type == CardType.Power || Regex.IsMatch(Text(c, target), "每当|每回合|回合开始|下回合")) v += _setup * Math.Clamp(left / 12.0, 0, 12) * (need > 25 ? .5 : 1) * (c.Type == CardType.Power ? 1 : .5);
            if (hits > 0 && Me.Character is Entelechia.Character.TheEntelechia) v += Math.Min(Trace, hits * (1 + N(Text(c, target), @"萃血(\d+)"))) * .9;
            return v;
        }
    }
}
