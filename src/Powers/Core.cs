namespace Entelechia.Powers;

public abstract class EntPower : CustomPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomPackedIconPath => Main.Image("powers/" + GetType().Name);
    public override string? CustomBigIconPath => Main.Image("powers/" + GetType().Name);

    protected bool IsMine(Player? player) => player != null && player == Owner.Player;
    /// <summary>攻击牌，或六足形态的攻击。后者没有对应的牌，<paramref name="card"/> 为空。</summary>
    protected bool IsMyAttack(Creature? dealer, CardModel? card, ValueProp props) =>
        dealer == Owner && props.IsPoweredAttack() && (card != null || Owner.Powers.Any(p => p is SixLeggedFormPower { Striking: true }));
}

/// <summary>本回合结束时移除。</summary>
public abstract class ThisTurnPower : EntPower
{
    public override async Task AfterSideTurnEndLate(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner)) await PowerCmd.Remove(this);
    }
}

/// <summary>让血痕不干涸的能力。</summary>
public interface IKeepsTrace;

/// <summary>血痕：还能收回的生命。攻击每次命中收回 1 点，萃血额外收回；回合结束时干涸三分之一。</summary>
public sealed class BloodTracePower : EntPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Kw.Bleed), HoverTipFactory.FromKeyword(Kw.Siphon)];

    /// <summary>萃血统一在这里结算：没有血痕就不需要收。</summary>
    public override async Task AfterDamageGiven(PlayerChoiceContext ctx, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? card)
    {
        if (!IsMyAttack(dealer, card, props) || result.UnblockedDamage <= 0 || target.Side == Owner.Side || Owner.Player is not { } player) return;
        await Siphon(ctx, player, 1 + ((card as EntCard)?.SiphonAmount ?? 0), quick: true);
    }

    public static async Task Siphon(PlayerChoiceContext ctx, Player player, int amount, bool quick = false)
    {
        if (amount <= 0) return;
        var got = await Blood.Recover(ctx, player, amount, quick);
        if (got <= 0) return;
        foreach (var l in Blood.Listeners(player)) await l.OnSiphoned(ctx, player, got);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || Owner.Player is not { } player || Blood.Trace(player) <= 0) return;
        // 向上取整，1 点也会干
        if (!Owner.Powers.Any(p => p is IKeepsTrace)) await PowerCmd.ModifyAmount(ctx, this, -((Blood.Trace(player) + 2) / 3), Owner, null, silent: true);
        foreach (var l in Blood.Listeners(player)) await l.OnTurnEndWithTrace(ctx, player);
    }
}
