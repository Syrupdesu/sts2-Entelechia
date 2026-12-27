namespace Entelechia.Cards;

// ───────────── 攻击 ─────────────

/// <summary>玫影</summary>
public sealed class RoseShadow : EntCard
{
    public RoseShadow() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { WithDamage(5, 2); WithSiphon(1); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, 2);
}

/// <summary>镰刃横扫</summary>
public sealed class ScytheSweep : EntCard
{
    public ScytheSweep() : base(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies) { WithDamage(5, 2); WithSiphon(1); }
    private bool Again => Battle.AttacksThisTurn(Owner).Any(c => c != this);
    protected override bool ShouldGlowGoldInternal => Again;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play, Again ? 2 : 1, Sweep);
}

/// <summary>镰抵咽喉</summary>
public sealed class BladeAtThroat : EntCard
{
    public BladeAtThroat() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { WithDamage(8, 1); WithVar("Edge", 4, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        await Self<ReadyScythePower>(ctx, V("Edge"));
    }
}

/// <summary>清扫痕迹</summary>
public sealed class SweepAway : EntCard
{
    public SweepAway() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { WithDamage(8, 3); WithVar("More", 5); WithBlock(5); WithTip(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        foreach (var c in await PickToExhaust(ctx, 1, 1))
        {
            if (c.Type == CardType.Attack && play.Target is { IsAlive: true } target)
                await CommonActions.CardAttack(this, play, target, V("More"), ValueProp.Move, 1, Slash).Execute(ctx);
            else if (c.Type == CardType.Skill) await Block(play);
        }
    }
}

/// <summary>匆匆一面</summary>
public sealed class PassingGlance : EntCard
{
    public PassingGlance() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { WithDamage(7); WithCards(1); WithTip(CardKeyword.Exhaust); WithCostUpgradeBy(-1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        if (PileType.Exhaust.GetPile(Owner).Cards.Any(Battle.CanRecall)) await Battle.Recall(ctx, Owner, 1, Battle.Prompt("TO_RECALL"));
        else await Draw(ctx);
    }
}

/// <summary>烛剪</summary>
public sealed class CandleSnips : EntCard
{
    public CandleSnips() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { WithDamage(7, 2); WithCandles(1); }
    protected override bool ShouldGlowGoldInternal => Candle.InHand(Owner).Count > 0;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var lit = Candle.InHand(Owner).Count > 0;
        await Hit(ctx, play, lit ? 2 : 1);
        if (!lit) await GiveCandles();
    }
}

/// <summary>浅尝</summary>
public sealed class SmallSip : EntCard
{
    public SmallSip() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { WithDamage(9, 2); WithSiphon(3, 1); WithVar("Guard", 2); WithTip(typeof(BloodTracePower)); }
    protected override bool ShouldGlowGoldInternal => Blood.Trace(Owner) > 0;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var before = Blood.Trace(Owner);
        await Hit(ctx, play);
        var got = before - Blood.Trace(Owner);
        if (got > 0) await CreatureCmd.GainBlock(Owner.Creature, got * N("Guard"), ValueProp.Unpowered, play);
    }
}

/// <summary>血线</summary>
public sealed class BloodThread : EntCard
{
    public BloodThread() : base(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { WithBleed(2); WithDamage(7, 3); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Bleed(ctx, play);
        await Hit(ctx, play);
    }
}

/// <summary>沉镰</summary>
public sealed class HeavyScythe : EntCard
{
    public HeavyScythe() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { WithDamage(18, 5); WithSiphon(5); }
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Hit(ctx, play);
}

/// <summary>见红</summary>
public sealed class DrawBlood : EntCard
{
    public DrawBlood() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { WithDamage(8, 2); WithPower<VulnerablePower>(1, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play);
        await Give<VulnerablePower>(ctx, play.Target, DynamicVars.Vulnerable.BaseValue);
    }
}

/// <summary>小石榴</summary>
public sealed class LittlePomegranate : EntCard
{
    public LittlePomegranate() : base(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies) { WithDamage(5, 2); WithBlock(5, 2); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Hit(ctx, play, 1, Bloody);
        await Block(play);
    }
}

// ───────────── 技能 ─────────────

/// <summary>收镰</summary>
public sealed class LowerTheScythe : EntCard
{
    public LowerTheScythe() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { WithBlock(7, 2); WithVar("Edge", 3, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await Self<ReadyScythePower>(ctx, V("Edge"));
    }
}

/// <summary>点烛</summary>
public sealed class LightCandles : EntCard
{
    public LightCandles() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { WithCandles(2, 1); WithTip(Kw.Burn); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Cast();
        await GiveCandles();
        foreach (var c in Candle.InHand(Owner)) await c.Burn(ctx);
    }
}

/// <summary>烛影</summary>
public sealed class CandleShadow : EntCard
{
    public CandleShadow() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { WithBlock(6, 3); WithCandles(1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await GiveCandles();
    }
}

/// <summary>善后</summary>
public sealed class TidyUp : EntCard
{
    public TidyUp() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithCards(1); WithBlock(3, 2); WithTip(CardKeyword.Exhaust); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 没有牌可消耗时什么也不做，否则两张善后能互相抽着空转
        if (await ExhaustFromHand(ctx, 1, 1) == 0) return;
        await Block(play);
        await Draw(ctx);
    }
}

/// <summary>妥善安置</summary>
public sealed class LayToRest : EntCard
{
    public LayToRest() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self)
    {
        WithCalculatedBlock(7, 2, (c, _) => Battle.ExhaustedThisTurn(c.Owner), ValueProp.Move, 3);
        WithTip(CardKeyword.Exhaust);
    }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        // 先消耗再结算格挡，这样自己消耗的那张也算进去
        var pile = PileType.Discard.GetPile(Owner);
        if (pile.Cards.Count > 0)
            foreach (var c in (await CardSelectCmd.FromCombatPile(ctx, pile, Owner, new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 0, 1))).ToList())
                await CardCmd.Exhaust(ctx, c);
        await Block(play);
    }
}

/// <summary>血幕</summary>
public sealed class BloodVeil : EntCard
{
    public BloodVeil() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { WithBleed(2); WithBlock(12, 4); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Bleed(ctx, play);
        await Block(play);
    }
}

/// <summary>每一滴血</summary>
public sealed class EveryDropSpeaks : EntCard
{
    public EveryDropSpeaks() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { WithBleed(3); WithCards(2); WithKeyword(CardKeyword.Exhaust, UpgradeType.Remove); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Bleed(ctx, play);
        await Draw(ctx);
    }
}

/// <summary>提裙致意</summary>
public sealed class Curtsy : EntCard
{
    public Curtsy() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { WithBlock(8, 3); WithCards(1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await Draw(ctx);
    }
}

/// <summary>假耳朵</summary>
public sealed class FalseEars : EntCard
{
    public FalseEars() : base(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy) { WithBlock(7, 1); WithPower<WeakPower>(1, 1); }
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Block(play);
        await Give<WeakPower>(ctx, play.Target, DynamicVars.Weak.BaseValue);
    }
}
