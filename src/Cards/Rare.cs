namespace Entelechia.Cards;

// ───────────── 攻击 ─────────────

/// <summary>绯红壁合</summary>
public sealed class CrimsonConvergence : EntCard
{
    public CrimsonConvergence() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies) { WithDamage(6, 2); WithVar("Hits", 5); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, N("Hits"), Sweep);
}

/// <summary>葬花</summary>
public sealed class ScatteredPetals : EntCard
{
    public ScatteredPetals() : base(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
    {
        WithDamage(5, 2);
        WithCalculatedVar("Hits", 2, 1, (c, _) => Battle.AttacksThisTurn(c.Owner).Count(o => o != c));
    }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, 2 + Battle.AttacksThisTurn(Owner).Count(o => o != this));
}

/// <summary>依次道别</summary>
public sealed class FarewellInTurn : EntCard
{
    public FarewellInTurn() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy) { WithCards(3, 1); WithKeywords(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        var pile = PileType.Exhaust.GetPile(Owner);
        if (!pile.Cards.Any(Fits)) return;
        var picked = (await CardSelectCmd.FromCombatPile(ctx, pile, Owner, new CardSelectorPrefs(Battle.Prompt("TO_FAREWELL"), 0, N("Cards")), Fits)).ToList();
        foreach (var c in picked)
        {
            if (CombatManager.Instance.IsOverOrEnding) return;
            await CardCmd.AutoPlay(ctx, c, c.TargetType == TargetType.AnyEnemy && play.Target is { IsAlive: true } t ? t : null);
        }
    }
    private static bool Fits(CardModel c) => c.Type == CardType.Attack && c is not FarewellInTurn;
}

/// <summary>斩断因缘</summary>
public sealed class SeverTies : EntCard
{
    public SeverTies() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy) { WithDamage(16, 5); WithTip(CardKeyword.Exhaust); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    public override async Task AfterCardExhausted(PlayerChoiceContext ctx, CardModel card, bool causedByEthereal)
    {
        if (card != this || CombatState is not { } combat) return;
        VfxCmd.PlayOnCreatureCenters(combat.HittableEnemies, Bloody);
        await CreatureCmd.Damage(ctx, combat.HittableEnemies, DynamicVars.Damage.BaseValue, ValueProp.Unpowered, Owner.Creature);
    }
}

/// <summary>燃尽</summary>
public sealed class BurnedOut : EntCard
{
    public BurnedOut() : base(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy) { WithCards(1); WithTip(typeof(Candle)); WithCostUpgradeBy(-1); }
    protected override bool ShouldGlowGoldInternal => Candle.InHand(Owner).Count > 0;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 先全部打出再抽牌，新抽到的牌不会挤掉还没打出的心烛
        var played = 0;
        foreach (var c in Candle.InHand(Owner))
        {
            if (CombatManager.Instance.IsOverOrEnding) return;
            await CardCmd.AutoPlay(ctx, c, play.Target is { IsAlive: true } t ? t : null);
            played++;
        }
        if (played > 0) await CardPileCmd.Draw(ctx, played * DynamicVars.Cards.BaseValue, Owner);
    }
}

/// <summary>引渡</summary>
public sealed class FerryAcross : EntCard
{
    public FerryAcross() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies) { WithDamage(16, 5); WithHeal(4, 2); WithTip(StaticHoverTip.Fatal); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 与原版的斩杀判定一致：召唤出来的小怪不算
        var counts = CombatState!.HittableEnemies.Where(e => e.Powers.All(p => p.ShouldOwnerDeathTriggerFatal())).ToHashSet();
        var attack = await CommonActions.CardAttack(this, play, 1, Sweep).Execute(ctx);
        var kills = attack.Results.SelectMany(r => r).Count(r => r.WasTargetKilled && counts.Contains(r.Receiver));
        if (kills > 0) await CreatureCmd.Heal(Owner.Creature, kills * DynamicVars.Heal.BaseValue);
    }
}

/// <summary>圆满实现：启动牌。类名是旧牌「不流血的死法」留下的，改名会让旧存档读不出这张牌。</summary>
public sealed class BloodlessDeath : EntCard
{
    private decimal _paid;
    public BloodlessDeath() : base(0, CardType.Skill, CardRarity.Rare, TargetType.Self) { WithBleed(1); WithVar("More", 4); WithEnergy(1, 1); WithCards(2); WithCandles(1); WithKeywords(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        await Bleed(ctx, play);
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
        await Draw(ctx);
        await GiveCandles();
        // 能从消耗牌堆取回重用，但一次比一次多流血
        AssertMutable();
        DynamicVars["Bleed"].BaseValue += V("More");
        _paid += V("More");
    }
    protected override void AfterDowngraded() { base.AfterDowngraded(); DynamicVars["Bleed"].BaseValue += _paid; }
}

/// <summary>久候</summary>
public sealed class LongWait : EntCard
{
    private decimal _grown;
    public LongWait() : base(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy) { WithDamage(10); WithVar("Growth", 2, 1); WithKeywords(CardKeyword.Retain); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
    public override Task AfterCardPlayed(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Card == this || play.Card.Owner != Owner || Pile?.Type != PileType.Hand) return Task.CompletedTask;
        AssertMutable();
        DynamicVars.Damage.BaseValue += V("Growth");
        _grown += V("Growth");
        return Task.CompletedTask;
    }
    protected override void AfterDowngraded() { base.AfterDowngraded(); DynamicVars.Damage.BaseValue += _grown; }
}

// ───────────── 技能 ─────────────

/// <summary>灵与欲的惜别</summary>
public sealed class PartingOfSoulAndFlesh : EntCard
{
    public PartingOfSoulAndFlesh() : base(2, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy) { WithVar("Loss", 7, 3); WithTip(typeof(Candle)); WithTip(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        foreach (var c in Candle.InHand(Owner))
        {
            await CardCmd.Exhaust(ctx, c);
            if (play.Target is not { IsAlive: true } target) continue;
            VfxCmd.PlayOnCreatureCenter(target, Bloody);
            await CreatureCmd.Damage(ctx, target, V("Loss"), ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, play);
        }
    }
}

/// <summary>烛光晚宴</summary>
public sealed class CandlelitDinner : EntCard
{
    public CandlelitDinner() : base(0, CardType.Skill, CardRarity.Rare, TargetType.Self) { WithVar("Extra", 0, 2); WithTip(typeof(Candle)); }
    protected override bool HasEnergyCostX => true;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        // 直接打出，不经过手牌
        var count = 3 * ResolveEnergyXValue() + N("Extra");
        for (var i = 0; i < count && !CombatManager.Instance.IsOverOrEnding && CombatState is { } combat; i++)
            await CardCmd.AutoPlay(ctx, combat.CreateCard<Candle>(Owner), null);
    }
}

/// <summary>一一清点</summary>
public sealed class CountEachOne : EntCard
{
    public CountEachOne() : base(0, CardType.Skill, CardRarity.Rare, TargetType.Self) { WithVar("Max", 2, 1); WithEnergy(1); WithTip(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var n = await ExhaustFromHand(ctx, 0, N("Max"));
        if (n > 0) await PlayerCmd.GainEnergy(n * DynamicVars.Energy.IntValue, Owner);
    }
}

/// <summary>如约归来：熄灭的心烛全部回来，再烧一次。</summary>
public sealed class AsPromised : EntCard
{
    public AsPromised() : base(2, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy)
    {
        WithCalculatedVar("Spent", 0, (c, _) => Spent(c.Owner).Count);
        WithTip(new TooltipSource(c => HoverTipFactory.FromCard<Candle>(c.IsUpgraded)));
    }
    private static List<CardModel> Spent(Player player) => PileType.Exhaust.GetPile(player).Cards.Where(c => c is Candle).ToList();
    protected override bool ShouldGlowGoldInternal => Spent(Owner).Count > 0;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        var first = true;
        foreach (var candle in Spent(Owner))
        {
            if (IsUpgraded) CardCmd.Upgrade(candle, MegaCrit.Sts2.Core.Nodes.CommonUi.CardPreviewStyle.None);
            await CardCmd.AutoPlay(ctx, candle, play.Target, AutoPlayType.Default, skipXCapture: false, skipCardPileVisuals: !first);
            first = false;
        }
    }
}

/// <summary>重盈</summary>
public sealed class Replenish : EntCard
{
    public Replenish() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self) { WithHeal(8, 4); WithKeywords(CardKeyword.Exhaust); WithTip(typeof(BloodTracePower)); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        await BloodTracePower.Siphon(ctx, Owner, int.MaxValue);
        if (Owner.Creature.CurrentHp * 2 < Owner.Creature.MaxHp) await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
    }
}

/// <summary>以血代酬</summary>
public sealed class PayInBlood : EntCard
{
    public PayInBlood() : base(0, CardType.Skill, CardRarity.Rare, TargetType.Self) { WithBleed(4, -1); WithKeywords(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        // 重复打出不加价，取更便宜的一档
        var price = N("Bleed");
        if (Owner.Creature.GetPower<PayInBloodPower>() is { } old) { if (old.Amount > price) await PowerCmd.ModifyAmount(ctx, old, price - old.Amount, Owner.Creature, this); }
        else await Self<PayInBloodPower>(ctx, price);
    }
}

/// <summary>放下镰刀</summary>
public sealed class LayDownTheScythe : EntCard
{
    public LayDownTheScythe() : base(2, CardType.Skill, CardRarity.Rare, TargetType.Self) => WithBlock(22, 6);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await Self<ScytheLaidDownPower>(ctx, 1);
    }
}

/// <summary>另一个名字</summary>
public sealed class AnotherName : EntCard
{
    public AnotherName() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self) { WithVar("Copies", 1, 1); WithKeywords(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var picked = (await CardSelectCmd.FromHand(ctx, Owner, new CardSelectorPrefs(Battle.Prompt("TO_COPY"), 1), null, this)).FirstOrDefault();
        if (picked == null) return;
        for (var i = 0; i < N("Copies"); i++)
        {
            var copy = picked.CreateClone();
            CardCmd.ApplyKeyword(copy, CardKeyword.Exhaust);
            await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, Owner);
        }
    }
}

// ───────────── 能力 ─────────────

/// <summary>越舞越深</summary>
public sealed class DeeperTheDance : EntPowerCard<DeeperTheDancePower>
{
    public DeeperTheDance() : base(1, CardRarity.Rare) { WithVar("Every", 6, -1); WithTip(typeof(StrengthPower)); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await base.OnPlay(ctx, play);
        Owner.Creature.GetPower<DeeperTheDancePower>()?.Quicken(N("Every"));
    }
}

/// <summary>长明</summary>
public sealed class EverburningLight : EntPowerCard<EverburningLightPower> { public EverburningLight() : base(2, CardRarity.Rare) { WithCandles(2); WithCostUpgradeBy(-1); } }

/// <summary>坎德勒小姐</summary>
public sealed class MissCandler : EntPowerCard<MissCandlerPower> { public MissCandler() : base(2, CardRarity.Rare, 2, 1) => WithCandles(2); }

/// <summary>玫瑰盛开之处</summary>
public sealed class WhereRosesBloom : EntPowerCard<WhereRosesBloomPower> { public WhereRosesBloom() : base(2, CardRarity.Rare, 3, 1) => WithTip(CardKeyword.Exhaust); }

/// <summary>回忆不是假的</summary>
public sealed class MemoriesAreReal : EntPowerCard<MemoriesAreRealPower> { public MemoriesAreReal() : base(2, CardRarity.Rare) { WithTip(CardKeyword.Exhaust); WithCostUpgradeBy(-1); } }

/// <summary>她就是血河</summary>
public sealed class SheIsTheRiver : EntPowerCard<SheIsTheRiverPower>
{
    // 层数含打出的这个回合
    public SheIsTheRiver() : base(2, CardRarity.Rare, SheIsTheRiverPower.Turns) { WithVar("More", SheIsTheRiverPower.Turns - 1); WithTip(typeof(BloodTracePower)); WithCostUpgradeBy(-1); }
}

/// <summary>不否认告别</summary>
public sealed class GoodbyesMatter : EntPowerCard<GoodbyesMatterPower>
{
    public GoodbyesMatter() : base(1, CardRarity.Rare) { WithEnergy(1); WithTip(typeof(BloodTracePower)); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await base.OnPlay(ctx, play);
        if (IsUpgraded) await Self<GoodbyesDrawPower>(ctx, 1);
    }
}

/// <summary>六足形态</summary>
public sealed class SixLeggedForm : EntPowerCard<SixLeggedFormPower> { public SixLeggedForm() : base(3, CardRarity.Rare, 3, 1) => WithTip(typeof(BloodTracePower)); }

/// <summary>卓越规划</summary>
public sealed class FinePlanning : EntPowerCard<FinePlanningPower> { public FinePlanning() : base(1, CardRarity.Rare) => WithCostUpgradeBy(-1); }
