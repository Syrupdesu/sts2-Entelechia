using Entelechia.Character;

namespace Entelechia.Potions;

[Pool(typeof(EntelechiaPotionPool))]
public abstract class EntPotion : CustomPotionModel
{
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    public override string? CustomPackedImagePath => Main.Image("potions/" + GetType().Name);
    public override string? CustomPackedOutlinePath => Main.Image("potions/" + GetType().Name + "_outline");
    public override string? CustomLargeImagePath => Main.Image("potions/" + GetType().Name);
}

/// <summary>血晶瓶</summary>
public sealed class CrystalBottle : EntPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(10, ValueProp.Unpowered)];
    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BloodTracePower>()];
    protected override async Task OnUse(PlayerChoiceContext ctx, Creature? target)
    {
        await BloodTracePower.Siphon(ctx, Owner, int.MaxValue);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null);
    }
}

/// <summary>一捧烛火</summary>
public sealed class HandfulOfFlames : EntPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Candles", 3)];
    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard(ModelDb.Card<Candle>())];
    protected override Task OnUse(PlayerChoiceContext ctx, Creature? target) => Candle.Give(Owner, DynamicVars["Candles"].IntValue);
}

/// <summary>未寄出的信</summary>
public sealed class UnsentLetter : EntPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];
    protected override async Task OnUse(PlayerChoiceContext ctx, Creature? target)
    {
        foreach (var c in await Battle.Recall(ctx, Owner, 1, Battle.Prompt("TO_RECALL"))) c.SetToFreeThisTurn();
    }
}
