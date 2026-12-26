namespace Entelechia.Cards;

public sealed class StrikeEntelechia : EntCard
{
    public StrikeEntelechia() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy) { WithDamage(6, 3); WithTags(CardTag.Strike); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
}

public sealed class DefendEntelechia : EntCard
{
    public DefendEntelechia() : base(1, CardType.Skill, CardRarity.Basic, TargetType.Self) { WithBlock(5, 3); WithTags(CardTag.Defend); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Block(play);
}

/// <summary>以血为引</summary>
public sealed class BloodPrimer : EntCard
{
    public BloodPrimer() : base(0, CardType.Skill, CardRarity.Basic, TargetType.Self) { WithBleed(2, -1); WithEnergy(1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        await Bleed(ctx, play);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
    }
}

/// <summary>萃取</summary>
public sealed class Extract : EntCard, ITranscendenceCard
{
    public Extract() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy) { WithDamage(8, 3); WithSiphon(3, 1); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    public CardModel GetTranscendenceTransformedCard() => ModelDb.Card<RiverFerriesYou>();
}

/// <summary>血河为你引渡（先古）：萃取的纯加强，费用和用法不变。</summary>
public sealed class RiverFerriesYou : EntCard
{
    public RiverFerriesYou() : base(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy) { WithDamage(20, 10); WithSiphon(8, 4); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, 1, Sweep);
}

/// <summary>玫瑰盛放的山谷（先古）</summary>
public sealed class ValleyOfRoses : EntPowerCard<ValleyOfRosesPower>, ITomeCard
{
    public ValleyOfRoses() : base(2, CardRarity.Ancient, 3, -2) { WithTip(Kw.Bleed); WithEnergy(1); }
}
