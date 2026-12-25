using MegaCrit.Sts2.Core.Models.CardPools;
using Entelechia.Character;

namespace Entelechia.Cards;

/// <summary>隐德来希所有卡牌的基类：一组简短的效果动词。</summary>
[Pool(typeof(EntelechiaCardPool))]
public abstract class EntCard(int cost, CardType type, CardRarity rarity, TargetType target) : ConstructedCardModel(cost, type, rarity, target)
{
    protected const string Slash = "vfx/vfx_attack_slash";
    protected const string Sweep = "vfx/vfx_giant_horizontal_slash";
    protected const string Bloody = "vfx/vfx_bloody_impact";

    public override string? CustomPortraitPath => Main.Image("cards/" + GetType().Name);

    protected decimal V(string name) => DynamicVars[name].BaseValue;
    protected int N(string name) => DynamicVars[name].IntValue;

    // ── 声明 ──
    protected void WithBleed(int amount, int upgrade = 0) { WithVar("Bleed", amount, upgrade); WithTip(Kw.Bleed); }
    protected void WithSiphon(int amount, int upgrade = 0) { WithVar("Siphon", amount, upgrade); WithTip(Kw.Siphon); }
    protected void WithCandles(int amount, int upgrade = 0) { WithVar("Candles", amount, upgrade); WithTip(typeof(Candle)); }

    /// <summary>每次命中额外收回的血痕（任何攻击本来就收 1 点）。</summary>
    public virtual int SiphonAmount => DynamicVars.ContainsKey("Siphon") ? N("Siphon") : 0;

    // ── 动作 ──
    protected Task Hit(PlayerChoiceContext ctx, CardPlay play, int hits = 1, string vfx = Slash) =>
        CommonActions.CardAttack(this, play, hits, vfx).Execute(ctx);
    protected Task Block(CardPlay play) => CommonActions.CardBlock(this, play);
    protected Task Draw(PlayerChoiceContext ctx) => CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    protected Task Bleed(PlayerChoiceContext ctx, CardPlay play) => Blood.Bleed(ctx, Owner, V("Bleed"), this, play);
    protected Task Cast() => CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
    protected Task Self<T>(PlayerChoiceContext ctx, decimal amount) where T : PowerModel => PowerCmd.Apply<T>(ctx, Owner.Creature, amount, Owner.Creature, this);
    protected Task Give<T>(PlayerChoiceContext ctx, Creature? target, decimal amount) where T : PowerModel =>
        target is { IsAlive: true } ? PowerCmd.Apply<T>(ctx, target, amount, Owner.Creature, this) : Task.CompletedTask;
    protected Task GiveCandles() => Candle.Give(Owner, N("Candles"));

    protected async Task<int> ExhaustFromHand(PlayerChoiceContext ctx, int min, int max) => (await PickToExhaust(ctx, min, max)).Count;
    protected async Task<List<CardModel>> PickToExhaust(PlayerChoiceContext ctx, int min, int max)
    {
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, min, max);
        var picked = (await CardSelectCmd.FromHand(ctx, Owner, prefs, null, this)).ToList();
        foreach (var c in picked) await CardCmd.Exhaust(ctx, c);
        return picked;
    }
}

/// <summary>能力牌：打出后获得 <c>Amount</c> 层对应能力。</summary>
public abstract class EntPowerCard<T> : EntCard where T : PowerModel
{
    protected EntPowerCard(int cost, CardRarity rarity, int amount = 1, int upgrade = 0) : base(cost, CardType.Power, rarity, TargetType.Self) => WithVar("Amount", amount, upgrade);

    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);
        await Self<T>(ctx, V("Amount"));
        // 有的能力附带心烛，单独抓到时也有用
        if (DynamicVars.ContainsKey("Candles")) await GiveCandles();
    }
}

/// <summary>心烛（衍生）：留在手中，每回合结束时燃烧；可以直接打出；被别的效果消耗时燃烧两次。</summary>
/// <remarks>
/// 不能用 OnTurnEndInHand：引擎会把这类牌强制送进弃牌堆，无视保留。
/// 必须放衍生牌池：放在角色卡池里会被攻击药水之类的随机生成抽到。
/// </remarks>
[Pool(typeof(TokenCardPool))]
public sealed class Candle : EntCard
{
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<EntelechiaCardPool>();

    public Candle() : base(0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy)
    {
        WithDamage(4, 2);
        WithVar("Burn", 2, 1);
        WithTip(Kw.Burn);
        WithKeywords(CardKeyword.Retain, CardKeyword.Exhaust);
    }

    private bool _played;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) { AssertMutable(); _played = true; return Hit(ctx, play); }

    // 吹熄：给消耗牌当燃料不该亏。打出后的那次消耗不算
    public override async Task AfterCardExhausted(PlayerChoiceContext ctx, CardModel card, bool causedByEthereal)
    {
        if (card != this) return;
        var played = _played;
        AssertMutable();
        _played = false;
        for (var i = 0; !played && i < 2; i++) await Burn(ctx);
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext ctx, CombatSide side, IEnumerable<Creature> participants)
    {
        if (participants.Contains(Owner.Creature) && Pile?.Type == PileType.Hand) await Burn(ctx);
    }

    /// <summary>燃烧一次：随机一名敌人失去生命，自己获得 1 点格挡。</summary>
    public async Task Burn(PlayerChoiceContext ctx)
    {
        var enemies = CombatState?.HittableEnemies.ToList() ?? [];
        if (enemies.Count == 0 || CombatManager.Instance.IsOverOrEnding) return;
        await CreatureCmd.GainBlock(Owner.Creature, 1, ValueProp.Unpowered, null);
        var amount = V("Burn") + Owner.Creature.GetPowerAmount<CandleWaxPower>();
        if (!Owner.Creature.HasPower<EverburningLightPower>()) enemies = [Owner.RunState.Rng.CombatTargets.NextItem(enemies)!];
        foreach (var e in enemies) VfxCmd.PlayOnCreatureCenter(e, "vfx/vfx_attack_blunt");
        await CreatureCmd.Damage(ctx, enemies, amount, ValueProp.Unblockable | ValueProp.Unpowered, Owner.Creature, this, null);
    }

    public static List<Candle> InHand(Player? player) => player == null ? [] : PileType.Hand.GetPile(player).Cards.OfType<Candle>().ToList();

    public static async Task Give(Player player, int count, Player? creator = null)
    {
        if (count <= 0 || CombatManager.Instance.IsOverOrEnding || player.Creature.CombatState is not { } combat) return;
        var cards = Enumerable.Range(0, count).Select(CardModel (_) => combat.CreateCard<Candle>(player)).ToList();
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, creator ?? player);
    }
}
