namespace Entelechia.Cards;

// ───────────── 攻击 ─────────────

/// <summary>双镰交错</summary>
public sealed class CrossedScythes : EntCard
{
    public CrossedScythes() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { WithDamage(5); WithVar("Hits", 3, 1); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, N("Hits"));
}

/// <summary>血流成河</summary>
public sealed class RiverOfBlood : EntCard
{
    public RiverOfBlood() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
    {
        WithDamage(5);
        WithVar("Per", 4, -1);
        WithTip(typeof(BloodTracePower));
    }
    protected override bool ShouldGlowGoldInternal => Blood.Trace(Owner) >= N("Per");
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, 1 + Blood.Trace(Owner) / N("Per"), Sweep);
}

/// <summary>起舞</summary>
public sealed class Twirl : EntCard
{
    public Twirl() : base(0, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies) { WithDamage(5, 2); WithSiphon(1); }
    protected override bool HasEnergyCostX => true;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, ResolveEnergyXValue(), Sweep);
}

/// <summary>坠镰</summary>
public sealed class FallingScythe : EntCard
{
    public FallingScythe() : base(3, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { WithDamage(7, 2); WithVar("Per", 4); WithTip(typeof(BloodTracePower)); }
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal original, out decimal modified)
    {
        var off = card == this ? Blood.Trace(Owner) / N("Per") : 0;
        modified = Math.Max(0, original - off);
        return off > 0;
    }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, 3);
}

/// <summary>借火</summary>
public sealed class BorrowedFlame : EntCard
{
    public BorrowedFlame() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
    {
        WithCalculatedDamage(7, 3, (c, _) => Candle.InHand(c.Owner).Count, ValueProp.Move, 0, 1);
        WithTip(typeof(Candle));
    }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
}

/// <summary>遗信</summary>
public sealed class LastLetter : EntCard
{
    private decimal _grown;
    public LastLetter() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { WithDamage(10); WithVar("Growth", 8, 4); WithKeywords(CardKeyword.Exhaust); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    public override Task AfterCardChangedPiles(CardModel card, PileType from, AbstractModel? clonedBy)
    {
        if (card != this || !Battle.Returned(card, from)) return Task.CompletedTask;
        AssertMutable();
        DynamicVars.Damage.BaseValue += V("Growth");
        _grown += V("Growth");
        return Task.CompletedTask;
    }
    protected override void AfterDowngraded() { base.AfterDowngraded(); DynamicVars.Damage.BaseValue += _grown; }
}

/// <summary>不速之客</summary>
public sealed class UninvitedGuest : EntCard
{
    private int _seen;
    public UninvitedGuest() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { WithDamage(11, 4); WithVar("Every", 3); WithKeywords(CardKeyword.Exhaust); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    public override async Task AfterCardExhausted(PlayerChoiceContext ctx, CardModel card, bool causedByEthereal)
    {
        if (card.Owner != Owner) return;
        AssertMutable();
        if (card == this) { _seen = 0; return; }
        if (Pile?.Type != PileType.Exhaust || ++_seen < N("Every") || Battle.HandSpace(Owner) <= 0) return;
        _seen = 0;
        await CardPileCmd.Add(this, PileType.Hand);
    }
}

/// <summary>滴血不漏</summary>
public sealed class NotADropSpilled : EntCard
{
    public NotADropSpilled() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { WithDamage(13, 5); WithVar("Per", 3); WithTip(typeof(BloodTracePower)); }
    public override int SiphonAmount => int.MaxValue / 2;
    protected override bool ShouldGlowGoldInternal => Blood.Trace(Owner) >= N("Per");
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var before = Blood.Trace(Owner);
        await Hit(ctx, play);
        var draw = (before - Blood.Trace(Owner)) / N("Per");
        if (draw > 0) await CardPileCmd.Draw(ctx, draw, Owner);
    }
}

/// <summary>追血</summary>
public sealed class BloodPursuit : EntCard
{
    public BloodPursuit() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { WithDamage(8, 1); WithSiphon(1); WithCards(1, 1); WithTip(typeof(BloodTracePower)); }
    protected override bool ShouldGlowGoldInternal => Blood.Trace(Owner) > 0;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var bloody = Blood.Trace(Owner) > 0;
        await Hit(ctx, play);
        if (bloody) await Draw(ctx);
    }
}

/// <summary>倒悬奇袭</summary>
public sealed class CeilingAmbush : EntCard
{
    public CeilingAmbush() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { WithDamage(13, 4); WithBlock(10, 3); }
    protected override bool ShouldGlowGoldInternal => CombatState?.HittableEnemies.Any(e => e.Monster?.IntendsToAttack ?? false) ?? false;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var attacking = play.Target?.Monster?.IntendsToAttack ?? false;
        await Hit(ctx, play);
        if (attacking) await Block(play);
    }
}

/// <summary>温柔审讯</summary>
public sealed class GentleInterrogation : EntCard
{
    public GentleInterrogation() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { WithDamage(7, 4); WithPower<WeakPower>(1); WithPower<VulnerablePower>(1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        await Give<WeakPower>(ctx, play.Target, DynamicVars.Weak.BaseValue);
        await Give<VulnerablePower>(ctx, play.Target, DynamicVars.Vulnerable.BaseValue);
    }
}

/// <summary>枯萎</summary>
public sealed class Wither : EntCard
{
    public Wither() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { WithDamage(8, 4); WithVar("Loss", 1); WithTip(typeof(StrengthPower)); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        await Give<StrengthPower>(ctx, play.Target, -V("Loss"));
    }
}

/// <summary>六足践踏</summary>
public sealed class SixLeggedTrample : EntCard
{
    public SixLeggedTrample() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies) { WithDamage(10, 3); WithBlock(5, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var attack = await CommonActions.CardAttack(this, play, 1, "vfx/vfx_heavy_blunt").Execute(ctx);
        for (var i = attack.Results.Sum(r => r.Count); i > 0; i--) await Block(play);
    }
}

// ───────────── 技能 ─────────────

/// <summary>引血成刃</summary>
public sealed class WhetWithBlood : EntCard
{
    public WhetWithBlood() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithBleed(3); WithVar("Edge", 2, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        await Bleed(ctx, play);
        await Self<WhettedPower>(ctx, V("Edge"));
    }
}

/// <summary>整盒蜡烛</summary>
public sealed class BoxOfCandles : EntCard
{
    public BoxOfCandles() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithVar("Full", 7, 2); WithTip(typeof(Candle)); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        await Candle.Give(Owner, N("Full") - PileType.Hand.GetPile(Owner).Cards.Count);
    }
}

/// <summary>满室烛光</summary>
public sealed class RoomfulOfLight : EntCard
{
    public RoomfulOfLight() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithVar("Times", 2, 1); WithTip(typeof(Candle)); WithTip(Kw.Burn); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        for (var i = 0; i < N("Times"); i++)
            foreach (var c in Candle.InHand(Owner)) await c.Burn(ctx);
    }
}

/// <summary>续烛</summary>
public sealed class TendTheFlame : EntCard
{
    public TendTheFlame() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
        WithCalculatedBlock(7, 2, (c, _) => Candle.InHand(c.Owner).Count, ValueProp.Move, 0, 1);
        WithTip(typeof(Candle));
    }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Block(play);
}

/// <summary>重逢</summary>
public sealed class Reunion : EntCard
{
    public Reunion() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) => WithKeyword(CardKeyword.Exhaust, UpgradeType.Remove);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        foreach (var c in await Battle.Recall(ctx, Owner, 1, Battle.Prompt("TO_RECALL"))) c.SetToFreeThisTurn();
    }
}

/// <summary>整理遗物</summary>
public sealed class SortBelongings : EntCard
{
    public SortBelongings() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithVar("Max", 3); WithBlock(5, 2); WithTip(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        for (var n = await ExhaustFromHand(ctx, 0, N("Max")); n > 0; n--) await Block(play);
    }
}

/// <summary>打捞残骸</summary>
public sealed class SalvageWreckage : EntCard
{
    public SalvageWreckage() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithVar("Look", 3); WithCards(2); WithKeywords(CardKeyword.Exhaust); WithCostUpgradeBy(-1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CardPileCmd.ShuffleIfNecessary(ctx, Owner);
        var top = PileType.Draw.GetPile(Owner).Cards.Take(N("Look")).ToList();
        if (top.Count > 0)
            foreach (var c in (await CardSelectCmd.FromSimpleGrid(ctx, top, Owner, new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, top.Count))).ToList())
                await CardCmd.Exhaust(ctx, c);
        await Draw(ctx);
    }
}

/// <summary>血的馈赠</summary>
public sealed class BloodGift : EntCard
{
    public BloodGift() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self) { WithBleed(4); WithEnergy(1, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        await Bleed(ctx, play);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
    }
}

/// <summary>血痂</summary>
public sealed class Scab : EntCard
{
    public Scab() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
        WithCalculatedBlock(6, 1, (c, _) => Blood.Trace(c.Owner), ValueProp.Move, 3);
        WithTip(typeof(BloodTracePower));
    }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await PowerCmd.Remove<BloodTracePower>(Owner.Creature);
    }
}

/// <summary>赊血</summary>
public sealed class BloodOnCredit : EntCard
{
    public BloodOnCredit() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithCards(3, 1); WithKeywords(CardKeyword.Exhaust); WithTip(typeof(BloodTracePower)); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Draw(ctx);
        await Self<BloodOnCreditPower>(ctx, 1);
    }
}

/// <summary>十分钟体检</summary>
public sealed class TenMinuteCheckup : EntCard
{
    public TenMinuteCheckup() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) => WithCards(3, 1);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Draw(ctx);
        var picked = (await CardSelectCmd.FromHand(ctx, Owner, new CardSelectorPrefs(Battle.Prompt("TO_DRAW_TOP"), 1), null, this)).FirstOrDefault();
        if (picked != null) await CardPileCmd.Add(picked, PileType.Draw, CardPilePosition.Top);
    }
}

/// <summary>披上血皮</summary>
public sealed class DonTheSkin : EntCard
{
    public DonTheSkin() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithBlock(12, 4); WithTip(typeof(FreePowerPower)); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await Self<FreePowerPower>(ctx, 1);
    }
}

/// <summary>安全屋</summary>
public sealed class Safehouse : EntCard
{
    public Safehouse() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithBlock(8, 3); WithVar("Keep", 2); WithTip(CardKeyword.Retain); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        foreach (var c in await CardSelectCmd.FromHand(ctx, Owner, new CardSelectorPrefs(Battle.Prompt("TO_KEEP"), 0, N("Keep")), c => !c.ShouldRetainThisTurn, this))
            CardCmd.ApplySingleTurnRetain(c);
    }
}

/// <summary>步步生花：每一步都落在敌人身上。类名是旧牌「一个好故事」留下的，改名会让旧存档读不出这张牌。</summary>
public sealed class AGoodStory : EntPowerCard<StepsInBloomPower>
{
    public AGoodStory() : base(1, CardRarity.Uncommon, 1, 1) => WithVar("Guard", 1);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await base.OnPlay(ctx, play);
        Owner.Creature.GetPower<StepsInBloomPower>()?.AddGuard(N("Guard"));
    }
}

/// <summary>玫瑰河畔的情报：找出关键牌。</summary>
public sealed class RoseRiverIntel : EntCard
{
    public RoseRiverIntel() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithCards(1); WithKeywords(CardKeyword.Exhaust); WithCostUpgradeBy(-1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        await CardPileCmd.ShuffleIfNecessary(ctx, Owner);
        var pile = PileType.Draw.GetPile(Owner);
        if (pile.Cards.Count == 0) return;
        foreach (var c in (await CardSelectCmd.FromCombatPile(ctx, pile, Owner, new CardSelectorPrefs(Battle.Prompt("TO_RECALL"), N("Cards")))).ToList())
            await CardPileCmd.Add(c, PileType.Hand);
    }
}

// ───────────── 能力 ─────────────

/// <summary>血镰回旋</summary>
public sealed class WhirlingScythes : EntPowerCard<WhirlingScythesPower> { public WhirlingScythes() : base(2, CardRarity.Uncommon) => WithCostUpgradeBy(-1); }

/// <summary>蜡烛匠人</summary>
public sealed class CandleMaker : EntPowerCard<CandleMakerPower>
{
    public CandleMaker() : base(1, CardRarity.Uncommon) { WithTip(typeof(Candle)); WithKeyword(CardKeyword.Innate, UpgradeType.Add); }
}

/// <summary>烛泪</summary>
public sealed class CandleWax : EntPowerCard<CandleWaxPower> { public CandleWax() : base(1, CardRarity.Uncommon, 1, 1) => WithCandles(1); }

/// <summary>习惯告别</summary>
public sealed class UsedToGoodbyes : EntPowerCard<UsedToGoodbyesPower> { public UsedToGoodbyes() : base(1, CardRarity.Uncommon, 2, 1) => WithTip(CardKeyword.Exhaust); }

/// <summary>血的记忆</summary>
public sealed class BloodMemory : EntPowerCard<BloodMemoryPower> { public BloodMemory() : base(1, CardRarity.Uncommon, 2, 1) { WithBleed(BloodMemoryPower.Drip); WithTip(typeof(BloodTracePower)); } }

/// <summary>玫瑰色故事</summary>
public sealed class RoseColoredTales : EntPowerCard<RoseColoredTalesPower> { public RoseColoredTales() : base(1, CardRarity.Uncommon) { WithEnergy(1); WithCostUpgradeBy(-1); } }

/// <summary>机械足</summary>
public sealed class MechanicalLegs : EntPowerCard<MechanicalLegsPower> { public MechanicalLegs() : base(1, CardRarity.Uncommon, 4, 2) { } }
