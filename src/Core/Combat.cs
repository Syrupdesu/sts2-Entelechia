using MegaCrit.Sts2.Core.Combat.History.Entries;

namespace Entelechia.Core;

/// <summary>查询战斗历史与消耗牌堆的小工具。</summary>
public static class Battle
{
    public static IEnumerable<CardModel> AttacksThisTurn(Player player) =>
        CombatManager.Instance.History.CardPlaysStarted
            .Where(e => e.CardPlay.Player == player && e.CardPlay.Card.Type == CardType.Attack && e.HappenedThisTurn(player.Creature.CombatState))
            .Select(e => e.CardPlay.Card);

    /// <summary>这张牌是否为本回合打出的第一张攻击牌（正在打出时也算）。</summary>
    public static bool IsFirstAttack(CardModel card)
    {
        var played = AttacksThisTurn(card.Owner).ToList();
        // 同一张牌取回后再打出，第二次不算第一张
        return played.FirstOrDefault() == card && played.Count(c => c == card) == 1;
    }

    public static int ExhaustedThisTurn(Player player) =>
        CombatManager.Instance.History.Entries.OfType<CardExhaustedEntry>().Count(e => e.Card.Owner == player && e.HappenedThisTurn(player.Creature.CombatState));

    public static bool Returned(CardModel card, PileType from) => from == PileType.Exhaust && card.Pile?.Type == PileType.Hand;

    public static int HandSpace(Player player) => CardPile.MaxCardsInHand - PileType.Hand.GetPile(player).Cards.Count;

    /// <summary>从消耗牌堆选牌放回手牌，不会超过手牌上限。取回类的牌不能被取回：两张“如约归来”会互相取回，形成零费无限。</summary>
    public static async Task<List<CardModel>> Recall(PlayerChoiceContext ctx, Player player, int count, LocString prompt, bool optional = false)
    {
        var n = Math.Min(count, HandSpace(player));
        var pile = PileType.Exhaust.GetPile(player);
        if (n <= 0 || !pile.Cards.Any(CanRecall)) return [];
        var picked = (await CardSelectCmd.FromCombatPile(ctx, pile, player, new CardSelectorPrefs(prompt, optional ? 0 : n, n), CanRecall)).ToList();
        if (picked.Count > 0) await CardPileCmd.Add(picked, PileType.Hand);
        return picked;
    }

    public static bool CanRecall(CardModel card) => card is not (PassingGlance or Reunion or AsPromised or HighnessVision);

    public static LocString Prompt(string key) => new("card_selection", "ENTELECHIA-" + key);
}
