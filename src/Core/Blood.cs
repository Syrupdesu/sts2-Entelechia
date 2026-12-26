namespace Entelechia.Core;

public static class Kw
{
    /// <summary>流血：失去生命并记为血痕。</summary>
    [CustomEnum("BLEED")] public static CardKeyword Bleed;
    /// <summary>萃血：命中时收回血痕。</summary>
    [CustomEnum("SIPHON")] public static CardKeyword Siphon;
    /// <summary>燃烧：心烛的效果。</summary>
    [CustomEnum("BURN")] public static CardKeyword Burn;
}

/// <summary>能力、遗物、卡牌实现它来响应流血与收血。</summary>
public interface IBloodListener
{
    /// <summary>流血之后。<paramref name="count"/> 是本回合第几次流血。</summary>
    Task OnBled(PlayerChoiceContext ctx, Player player, int count) => Task.CompletedTask;
    /// <summary>战斗中收回血痕之后。</summary>
    Task OnSiphoned(PlayerChoiceContext ctx, Player player, int amount) => Task.CompletedTask;
    /// <summary>回合结束时还有血痕（不管这次会不会干涸）。</summary>
    Task OnTurnEndWithTrace(PlayerChoiceContext ctx, Player player) => Task.CompletedTask;
}

/// <summary>核心机制：流血、收回血痕、干涸。</summary>
public static class Blood
{
    private sealed class Count { public int Turn = -1; public int Value; }
    private static readonly SpireField<PlayerCombatState, Count> Bleeds = new(() => new Count());

    public static int Trace(Player? player) => player?.Creature.GetPowerAmount<BloodTracePower>() ?? 0;

    /// <summary>本回合流血的次数。</summary>
    public static int BleedsThisTurn(Player? player) =>
        player?.PlayerCombatState is { } s && Bleeds[s] is { } c && c.Turn == s.TurnNumber ? c.Value : 0;

    public static async Task Bleed(PlayerChoiceContext ctx, Player player, decimal amount, CardModel? card = null, CardPlay? play = null)
    {
        if (amount <= 0 || player.PlayerCombatState is not { } state) return;
        var me = player.Creature;
        VfxCmd.PlayOnCreatureCenter(me, "vfx/vfx_bloody_impact");
        var results = await CreatureCmd.Damage(ctx, me, amount, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, card, play);
        if (me.IsDead) return;
        var count = Bleeds[state]!;
        if (count.Turn != state.TurnNumber) { count.Turn = state.TurnNumber; count.Value = 0; }
        count.Value++;
        // 只记真正失去的生命，被其他效果免掉的部分不能收回
        var lost = results.Where(r => r.Receiver == me).Sum(r => r.UnblockedDamage);
        if (lost > 0) await PowerCmd.Apply<BloodTracePower>(ctx, me, lost, me, card);
        foreach (var l in Listeners(player)) await l.OnBled(ctx, player, count.Value);
    }

    /// <summary>
    /// 收回至多 <paramref name="max"/> 点血痕，返回实际收回的数量。
    /// <paramref name="quick"/>：不停顿。攻击每命中一个敌人都收一次，每次停半秒，群攻多段会卡好几秒。
    /// </summary>
    public static async Task<int> Recover(PlayerChoiceContext ctx, Player player, int max, bool quick = false)
    {
        if (player.Creature.GetPower<BloodTracePower>() is not { } trace || player.Creature.IsDead) return 0;
        var amount = Math.Min(max, trace.Amount);
        if (amount <= 0) return 0;
        // 在异步方法里设置，返回后自动还原，不影响调用者
        SkipPause.Active.Value = quick;
        await PowerCmd.ModifyAmount(ctx, trace, -amount, player.Creature, null, silent: true);
        await CreatureCmd.Heal(player.Creature, amount, playAnim: false);
        return amount;
    }

    public static IEnumerable<IBloodListener> Listeners(Player player)
    {
        var me = player.Creature;
        IEnumerable<AbstractModel> all = [.. me.Powers, .. player.Relics, .. player.PlayerCombatState?.AllCards ?? []];
        return all.OfType<IBloodListener>().ToList();
    }
}

/// <summary>隐德来希被敌人打掉的生命，有一半化为血痕。不做成遗物：初始遗物会被换掉。</summary>
public sealed class WoundsLeaveTrace() : CustomSingletonModel(HookType.Combat)
{
    public override async Task AfterDamageReceived(PlayerChoiceContext ctx, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? card)
    {
        if (target.Player?.Character is not Character.TheEntelechia || target.IsDead || dealer == null || dealer.Side == target.Side) return;
        var trace = result.UnblockedDamage / 2;
        if (trace > 0) await PowerCmd.Apply<BloodTracePower>(ctx, target, trace, target, null);
    }
}
