using Entelechia.Character;
using MegaCrit.Sts2.Core.Rooms;

namespace Entelechia.Relics;

[Pool(typeof(EntelechiaRelicPool))]
public abstract class EntRelic : CustomRelicModel
{
    public override string PackedIconPath => Main.Image("relics/" + GetType().Name);
    protected override string PackedIconOutlinePath => Main.Image("relics/" + GetType().Name + "_outline");
    protected override string BigIconPath => Main.Image("relics/" + GetType().Name);

    protected static IHoverTip Tip(CardKeyword keyword) => HoverTipFactory.FromKeyword(keyword);
    protected bool IsFirstTurn => Owner.PlayerCombatState is { TurnNumber: <= 1 };

    private bool _used;
    /// <summary>每场战斗一次的开关。</summary>
    protected bool UseOnce() { if (_used) return false; AssertMutable(); return _used = true; }
    public override Task BeforeCombatStart() { AssertMutable(); _used = false; return Task.CompletedTask; }
}

/// <summary>空银链（初始）：战斗结束时收回一部分血痕。</summary>
public sealed class BareSilverChain : EntRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Save", 8)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BloodTracePower>()];
    public override RelicModel GetUpgradeReplacement() => ModelDb.Relic<BloodCrystalChain>();
    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (Owner.Creature.IsDead || Blood.Trace(Owner) <= 0) return;
        Flash();
        await Blood.Recover(new ThrowingPlayerChoiceContext(), Owner, DynamicVars["Save"].IntValue);
    }
}

/// <summary>凝血银链（初始升级）：战斗结束时收回全部血痕，再回复生命。</summary>
public sealed class BloodCrystalChain : EntRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(6)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BloodTracePower>()];
    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (Owner.Creature.IsDead) return;
        Flash();
        await Blood.Recover(new ThrowingPlayerChoiceContext(), Owner, int.MaxValue);
        await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
    }
}

/// <summary>无人机翅膀胸针</summary>
public sealed class DroneWingBrooch : EntRelic, IBloodListener
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip(Kw.Bleed), HoverTipFactory.ForEnergy(this)];
    public async Task OnBled(PlayerChoiceContext ctx, Player player, int count)
    {
        if (!UseOnce()) return;
        Flash();
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, player);
    }
}

/// <summary>旧烛剪</summary>
public sealed class OldCandleSnuffer : EntRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Candles", 1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard(ModelDb.Card<Candle>())];
    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext ctx, ICombatState combatState)
    {
        if (player != Owner || !IsFirstTurn) return;
        Flash();
        await Candle.Give(player, DynamicVars["Candles"].IntValue);
    }
}

/// <summary>碎戒指</summary>
public sealed class BrokenRing : EntRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip(CardKeyword.Exhaust)];
    public override async Task AfterCardExhausted(PlayerChoiceContext ctx, CardModel card, bool causedByEthereal)
    {
        if (card.Owner != Owner || !UseOnce()) return;
        Flash();
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
}

/// <summary>高卢玫瑰蜡烛</summary>
public sealed class GaulishRoseCandle : EntRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(1, ValueProp.Unpowered)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromCard(ModelDb.Card<Candle>())];
    public override async Task AfterCardExhausted(PlayerChoiceContext ctx, CardModel card, bool causedByEthereal)
    {
        if (card.Owner != Owner || card is not Candle) return;
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null);
    }
}

/// <summary>血样试管</summary>
public sealed class BloodVial : EntRelic, IBloodListener
{
    private int _turn = -1;
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip(Kw.Siphon)];
    public override Task BeforeCombatStart() { AssertMutable(); _turn = -1; return base.BeforeCombatStart(); }
    public async Task OnSiphoned(PlayerChoiceContext ctx, Player player, int amount)
    {
        var turn = player.PlayerCombatState!.TurnNumber;
        if (_turn == turn) return;
        AssertMutable();
        _turn = turn;
        Flash();
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, player);
    }
}

/// <summary>安全屋钥匙</summary>
public sealed class SafehouseKey : EntRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(3, ValueProp.Unpowered)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [Tip(CardKeyword.Exhaust)];
    public override async Task AfterCardChangedPiles(CardModel card, PileType from, AbstractModel? clonedBy)
    {
        if (card.Owner != Owner || !Battle.Returned(card, from) || CombatManager.Instance.IsOverOrEnding) return;
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, null);
    }
}

/// <summary>残缺的雇佣合同</summary>
public sealed class TornContract : EntRelic
{
    private int _turn = -1, _hits;
    public override RelicRarity Rarity => RelicRarity.Shop;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Hits", 3), new DamageVar(4, ValueProp.Unpowered)];
    public override bool ShowCounter => CombatManager.Instance.IsInProgress;
    public override int DisplayAmount => Math.Min(_hits, DynamicVars["Hits"].IntValue);
    public override Task BeforeCombatStart() { AssertMutable(); _turn = -1; _hits = 0; InvokeDisplayAmountChanged(); return base.BeforeCombatStart(); }
    public override async Task AfterDamageGiven(PlayerChoiceContext ctx, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? card)
    {
        if (dealer != Owner.Creature || card == null || !props.IsPoweredAttack() || target.Side == dealer.Side) return;
        AssertMutable();
        var turn = Owner.PlayerCombatState!.TurnNumber;
        if (_turn != turn) { _turn = turn; _hits = 0; }
        _hits++;
        InvokeDisplayAmountChanged();
        if (_hits != DynamicVars["Hits"].IntValue) return;
        Flash();
        await CreatureCmd.Damage(ctx, Owner.Creature.CombatState!.HittableEnemies, DynamicVars.Damage, Owner.Creature);
    }
}
