using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Players;

namespace Entelechia.Powers;

// ───────────── 血镰 ─────────────

/// <summary>你的下一张攻击牌每段伤害提高，留到打出为止。</summary>
public sealed class ReadyScythePower : EntPower
{
    private sealed class Data { public CardModel? Card; public int Spent; }
    protected override object InitInternalData() => new Data();

    public override Task BeforeCardPlayed(CardPlay play)
    {
        var d = GetInternalData<Data>();
        if (d.Card == null && IsMine(play.Player) && play.Card.Type == CardType.Attack) { d.Card = play.Card; d.Spent = Amount; }
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? card, CardPlay? play)
    {
        if (!IsMyAttack(dealer, card, props) || card?.Type != CardType.Attack) return 0;
        var d = GetInternalData<Data>();
        return d.Card == null ? Amount : d.Card == card ? d.Spent : 0;
    }

    // 打出时又叠加的层数（例如连打两张镰抵咽喉）要留给下一张
    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay play)
    {
        var d = GetInternalData<Data>();
        if (d.Card != play.Card || !play.IsLastInSeries) return;
        d.Card = null;
        await PowerCmd.ModifyAmount(ctx, this, -d.Spent, Owner, null, silent: true);
    }
}

/// <summary>引血成刃：本回合攻击每段伤害提高。</summary>
public sealed class WhettedPower : ThisTurnPower
{
    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? card, CardPlay? play) =>
        IsMyAttack(dealer, card, props) ? Amount : 0;
}

/// <summary>血镰回旋：多段攻击，以及每回合第一张攻击牌，额外命中。后者让它没有多段牌时也有用。</summary>
public sealed class WhirlingScythesPower : EntPower
{
    public override int ModifyAttackHitCount(AttackCommand attack, int hitCount) =>
        attack.Attacker == Owner && attack.ModelSource is CardModel card && (hitCount >= 2 || hitCount == 1 && card.Type == CardType.Attack && Battle.IsFirstAttack(card)) ? hitCount + Amount : hitCount;
}

/// <summary>越舞越深：每命中若干次获得力量。</summary>
public sealed class DeeperTheDancePower : EntPower
{
    private sealed class Data { public int Hits; public int Every = 6; }
    protected override object InitInternalData() => new Data();
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Left", 6)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    /// <summary>叠加了升级与未升级的版本时，取更快的一档。</summary>
    public void Quicken(int every)
    {
        var d = GetInternalData<Data>();
        d.Every = Math.Min(d.Every, every);
        DynamicVars["Left"].BaseValue = Math.Max(1, d.Every - d.Hits);
    }

    public override async Task AfterDamageGiven(PlayerChoiceContext ctx, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? card)
    {
        if (!IsMyAttack(dealer, card, props)) return;
        var d = GetInternalData<Data>();
        var full = ++d.Hits >= d.Every;
        if (full) d.Hits = 0;
        DynamicVars["Left"].BaseValue = d.Every - d.Hits;
        if (!full) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(ctx, Owner, Amount, Owner, null);
    }
}

// ───────────── 心烛 ─────────────

/// <summary>蜡烛匠人</summary>
public sealed class CandleMakerPower : EntPower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (!IsMine(player)) return;
        Flash();
        await Candle.Give(player, Amount);
    }
}

/// <summary>烛泪：燃烧更猛。数值在 <see cref="Candle.Burn"/> 里读取。</summary>
public sealed class CandleWaxPower : EntPower;

/// <summary>长明：燃烧波及所有敌人。</summary>
public sealed class EverburningLightPower : EntPower
{
    public override PowerStackType StackType => PowerStackType.Single;
}

/// <summary>坎德勒小姐：打出心烛，或回合结束时留着心烛，都获得格挡。</summary>
public sealed class MissCandlerPower : EntPower
{
    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay play)
    {
        if (!IsMine(play.Player) || play.Card is not Candle) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || Candle.InHand(Owner.Player).Count is not (> 0 and var n)) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount * n, ValueProp.Unpowered, null);
    }
}

// ───────────── 告别 ─────────────

/// <summary>习惯告别：回合开始时可以烧掉一张手牌；每回合前几次消耗时抽牌。</summary>
public sealed class UsedToGoodbyesPower : EntPower
{
    private sealed class Data { public int Turn = -1; public int Used; }
    protected override object InitInternalData() => new Data();

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (!IsMine(player) || PileType.Hand.GetPile(player).Cards.Count == 0) return;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, 1);
        foreach (var c in (await CardSelectCmd.FromHand(ctx, player, prefs, null, this)).ToList()) await CardCmd.Exhaust(ctx, c);
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext ctx, CardModel card, bool causedByEthereal)
    {
        if (!IsMine(card.Owner) || Owner.Player!.PlayerCombatState is not { Phase: PlayerTurnPhase.Start or PlayerTurnPhase.AutoPrePlay or PlayerTurnPhase.Play } state) return;
        var d = GetInternalData<Data>();
        if (d.Turn != state.TurnNumber) { d.Turn = state.TurnNumber; d.Used = 0; }
        if (d.Used >= Amount) return;
        d.Used++;
        Flash();
        await CardPileCmd.Draw(ctx, 1, Owner.Player);
    }
}

/// <summary>玫瑰盛开之处：每次消耗牌、每次取回牌，格挡并伤敌。</summary>
public sealed class WhereRosesBloomPower : EntPower
{
    public override async Task AfterCardChangedPiles(CardModel card, PileType from, AbstractModel? clonedBy)
    {
        if (IsMine(card.Owner) && Battle.Returned(card, from)) await Bloom(new ThrowingPlayerChoiceContext());
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext ctx, CardModel card, bool causedByEthereal)
    {
        if (IsMine(card.Owner)) await Bloom(ctx);
    }

    private async Task Bloom(PlayerChoiceContext ctx)
    {
        if (CombatManager.Instance.IsOverOrEnding) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        await CreatureCmd.Damage(ctx, CombatState.HittableEnemies, Amount, ValueProp.Unpowered, Owner);
    }
}

/// <summary>回忆不是假的：回合开始时取回一张牌。</summary>
public sealed class MemoriesAreRealPower : EntPower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (!IsMine(player)) return;
        if ((await Battle.Recall(ctx, player, Amount, Battle.Prompt("TO_RECALL"), optional: true)).Count > 0) Flash();
    }
}

// ───────────── 鲜血 ─────────────

/// <summary>赊血：本回合血痕不干涸。</summary>
public sealed class BloodOnCreditPower : ThisTurnPower, IKeepsTrace
{
    public override PowerStackType StackType => PowerStackType.Single;
}

/// <summary>她就是血河：有限的几个回合内，失去的生命都先欠着，到期一次还清。层数是剩余回合。</summary>
public sealed class SheIsTheRiverPower : EntPower, IKeepsTrace
{
    public const int Turns = 3;
    private sealed class Data { public decimal Owed; }
    protected override object InitInternalData() => new Data();
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BloodTracePower>()];

    // 用 Late：先让其他减伤生效
    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? card)
    {
        if (target != Owner || amount <= 0) return amount;
        GetInternalData<Data>().Owed += amount;
        return 0;
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        var d = GetInternalData<Data>();
        var owed = d.Owed;
        d.Owed = 0;
        if (owed <= 0) return;
        Flash();
        await PowerCmd.Apply<BloodTracePower>(new ThrowingPlayerChoiceContext(), Owner, owed, Owner, null);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner)) return;
        if (Amount > 1) { await PowerCmd.Decrement(this); return; }
        var debt = Blood.Trace(Owner.Player);
        await PowerCmd.Remove(this);
        if (debt <= 0) return;
        await PowerCmd.Remove<BloodTracePower>(Owner);
        await CreatureCmd.Damage(ctx, Owner, debt, ValueProp.Unblockable | ValueProp.Unpowered, null, null, null);
    }
}

/// <summary>血的记忆：每回合开始流一点血，前几次收回血痕时抽牌。自己流血，所以不靠别的流血牌也能触发。</summary>
public sealed class BloodMemoryPower : EntPower, IBloodListener
{
    public const int Drip = 1;
    private sealed class Data { public int Turn = -1, Used; }
    protected override object InitInternalData() => new Data();
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Kw.Bleed), HoverTipFactory.FromPower<BloodTracePower>()];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        // 只剩 1 点生命时不流，免得能力自己把人流死
        if (IsMine(player) && Owner.CurrentHp > Drip) await Blood.Bleed(ctx, player, Drip);
    }

    public async Task OnSiphoned(PlayerChoiceContext ctx, Player player, int amount)
    {
        var d = GetInternalData<Data>();
        var turn = player.PlayerCombatState!.TurnNumber;
        if (d.Turn != turn) { d.Turn = turn; d.Used = 0; }
        if (d.Used >= Amount) return;
        d.Used++;
        Flash();
        await CardPileCmd.Draw(ctx, 1, player);
    }
}

/// <summary>玫瑰色故事：每回合打出第三张攻击牌时获得能量。心烛也是攻击牌。</summary>
public sealed class RoseColoredTalesPower : EntPower
{
    private const int Every = 3;
    private sealed class Data { public int Turn = -1, Attacks; }
    protected override object InitInternalData() => new Data();
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.ForEnergy(this)];

    public override async Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay play)
    {
        if (!IsMine(play.Player) || play.Card.Type != CardType.Attack) return;
        var d = GetInternalData<Data>();
        var turn = Owner.Player!.PlayerCombatState!.TurnNumber;
        if (d.Turn != turn) { d.Turn = turn; d.Attacks = 0; }
        if (++d.Attacks != Every) return;
        Flash();
        await PlayerCmd.GainEnergy(Amount, Owner.Player);
    }
}

/// <summary>不否认告别：回合结束时还有血痕，下回合得到补偿。</summary>
public sealed class GoodbyesMatterPower : EntPower, IBloodListener
{
    public async Task OnTurnEndWithTrace(PlayerChoiceContext ctx, Player player)
    {
        Flash();
        await PowerCmd.Apply<EnergyNextTurnPower>(ctx, Owner, Amount, Owner, null);
    }
}

/// <summary>不否认告别+：额外抽牌的部分。</summary>
public sealed class GoodbyesDrawPower : EntPower, IBloodListener
{
    public async Task OnTurnEndWithTrace(PlayerChoiceContext ctx, Player player)
    {
        Flash();
        await PowerCmd.Apply<DrawCardsNextTurnPower>(ctx, Owner, Amount, Owner, null);
    }
}

/// <summary>以血代酬：本回合用血付费。</summary>
public sealed class PayInBloodPower : ThisTurnPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Kw.Bleed)];

    private bool Applies(CardModel card) => card.Owner == Owner.Player && !card.EnergyCost.CostsX;

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal original, out decimal modified)
    {
        modified = original;
        if (!Applies(card) || original <= 0) return false;
        modified = 0;
        return true;
    }

    // 付费发生在效果之前，这样这张牌自己的萃血就能收回刚付出的血
    public override async Task BeforeCardPlayed(CardPlay play)
    {
        if (play.IsAutoPlay || !play.IsFirstInSeries || !Applies(play.Card)) return;
        var cost = play.Card.EnergyCost.GetWithModifiers(CostModifiers.Local);
        if (play.Card is FallingScythe) cost = Math.Max(0, cost - (Blood.Trace(Owner.Player) > 0 ? 1 : 0));
        await Blood.Bleed(new ThrowingPlayerChoiceContext(), Owner.Player!, cost * Amount, play.Card, play);
    }
}

// ───────────── 通用 ─────────────

/// <summary>机械足</summary>
public sealed class MechanicalLegsPower : EntPower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (!IsMine(player)) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>放下镰刀：本回合不能打出攻击牌。</summary>
public sealed class ScytheLaidDownPower : ThisTurnPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) => card.Owner != Owner.Player || card.Type != CardType.Attack;
}

/// <summary>六足形态：每回合开始时攻击随机敌人 6 次，然后变强。层数是每次的伤害；每张牌各算各的，才能各自变强。</summary>
public sealed class SixLeggedFormPower : EntPower
{
    private const int Legs = 6;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BloodTracePower>()];

    /// <summary>正在出击。这几下没有对应的牌，靠它认出是攻击，好收回血痕。</summary>
    public bool Striking { get; private set; }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (!IsMine(player)) return;
        Flash();
        await CreatureCmd.TriggerAnim(Owner, "Attack", player.Character.AttackAnimDelay);
        AssertMutable();
        Striking = true;
        try
        {
            for (var i = 0; i < Legs; i++)
            {
                if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || Owner.CombatState?.HittableEnemies is not { Count: > 0 } enemies) return;
                var target = player.RunState.Rng.CombatTargets.NextItem(enemies)!;
                VfxCmd.PlayOnCreatureCenter(target, "vfx/vfx_attack_slash");
                await CreatureCmd.Damage(ctx, [target], Amount, ValueProp.Move, Owner);
                await Cmd.CustomScaledWait(.05f, .1f);
            }
        }
        finally { Striking = false; }
        if (!Owner.IsDead && !CombatManager.Instance.IsOverOrEnding) await PowerCmd.ModifyAmount(ctx, this, 1, Owner, null, silent: true);
    }
}

/// <summary>卓越规划：每回合多抽牌。</summary>
public sealed class FinePlanningPower : EntPower
{
    public override decimal ModifyHandDraw(Player player, decimal count) => IsMine(player) ? count + Amount : count;
}

/// <summary>步步生花：攻击每次命中多造成伤害，并获得格挡。层数是伤害，格挡单独记。</summary>
public sealed class StepsInBloomPower : EntPower
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Guard", 0)];
    public void AddGuard(int n) => DynamicVars["Guard"].BaseValue += n;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? card, CardPlay? play) =>
        IsMyAttack(dealer, card, props) ? Amount : 0;

    public override async Task AfterDamageGiven(PlayerChoiceContext ctx, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? card)
    {
        if (IsMyAttack(dealer, card, props)) await CreatureCmd.GainBlock(Owner, DynamicVars["Guard"].BaseValue, ValueProp.Unpowered, null);
    }
}

/// <summary>玫瑰盛放的山谷（先古）：每回合流血，换取抽牌和能量。层数即流血量。</summary>
public sealed class ValleyOfRosesPower : EntPower
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(Kw.Bleed), HoverTipFactory.ForEnergy(this)];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx, Player player)
    {
        if (!IsMine(player)) return;
        Flash();
        await Blood.Bleed(ctx, player, Amount);
        if (Owner.IsDead) return;
        await PlayerCmd.GainEnergy(1, player);
        await CardPileCmd.Draw(ctx, 1, player);
    }
}

// ───────────── 联机 ─────────────

/// <summary>共舞：本回合该玩家的攻击更痛，并替施放者收血。</summary>
public sealed class DanceTogetherPower : ThisTurnPower
{
    private const int Siphon = 2;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? card, CardPlay? play) =>
        IsMyAttack(dealer, card, props) ? Amount : 0;

    public override async Task AfterDamageGiven(PlayerChoiceContext ctx, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? card)
    {
        if (IsMyAttack(dealer, card, props) && result.UnblockedDamage > 0 && Applier?.Player is { } partner)
            await BloodTracePower.Siphon(ctx, partner, Siphon, quick: true);
    }
}

/// <summary>血镰附身：该玩家回合结束时，血镰切割所有敌人。</summary>
public sealed class HauntingScythePower : EntPower
{
    public override async Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner)) return;
        Flash();
        await CreatureCmd.Damage(ctx, CombatState.HittableEnemies, Amount, ValueProp.Unpowered, Owner);
    }
}
