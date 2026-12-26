namespace Entelechia.Cards;

public abstract class PartnerCard(int cost, CardType type, CardRarity rarity, TargetType target) : EntCard(cost, type, rarity, target)
{
    public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
}

/// <summary>输血</summary>
public sealed class Transfusion : PartnerCard
{
    public Transfusion() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly) { WithBleed(5); WithEnergy(2, 1); WithCards(1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target?.Player is not { } ally) return;
        await Cast();
        await Bleed(ctx, play);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, ally);
        await CardPileCmd.DrawWithoutBlockingOnOtherPlayers(ctx, DynamicVars.Cards.BaseValue, ally, this);
    }
}

/// <summary>共舞</summary>
public sealed class DanceTogether : PartnerCard
{
    public DanceTogether() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyAlly) { WithVar("Edge", 4); WithSiphon(2); WithCostUpgradeBy(-1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        await Give<DanceTogetherPower>(ctx, play.Target, V("Edge"));
    }
}

/// <summary>分你一支烛</summary>
public sealed class CandleForYou : PartnerCard
{
    public CandleForYou() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllAllies) => WithCandles(2, 1);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        foreach (var p in CombatState!.Players.Where(p => p.Creature.IsAlive).ToList()) await Candle.Give(p, N("Candles"), Owner);
    }
}

/// <summary>血镰附身</summary>
public sealed class HauntingScythe : PartnerCard
{
    public HauntingScythe() : base(2, CardType.Power, CardRarity.Rare, TargetType.AnyAlly) => WithVar("Amount", 12, 5);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        await Give<HauntingScythePower>(ctx, play.Target, V("Amount"));
    }
}

/// <summary>殿下的愿景：每名玩家随机取回一张，避免跨玩家选牌时互相等待。</summary>
public sealed class HighnessVision : PartnerCard
{
    public HighnessVision() : base(1, CardType.Skill, CardRarity.Rare, TargetType.AllAllies) { WithKeywords(CardKeyword.Exhaust); WithCostUpgradeBy(-1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        foreach (var p in CombatState!.Players.Where(p => p.Creature.IsAlive).ToList())
        {
            var options = PileType.Exhaust.GetPile(p).Cards.Where(c => Battle.CanRecall(c) && !c.Keywords.Contains(CardKeyword.Unplayable)).ToList();
            if (options.Count == 0 || Battle.HandSpace(p) <= 0) continue;
            var card = Owner.RunState.Rng.CombatCardSelection.NextItem(options)!;
            await CardPileCmd.Add(card, PileType.Hand);
            card.SetToFreeThisTurn();
        }
    }
}
