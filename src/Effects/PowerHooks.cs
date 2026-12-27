using Entelechia.Cards;
using Entelechia.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx.Cards;
using MegaCrit.Sts2.Core.ValueProps;

namespace EntelechiaFX;

/// <summary>六足形态出击。足什么时候长出来由 <see cref="Aura"/> 看能力在不在。</summary>
[HarmonyPatch(typeof(SixLeggedFormPower), nameof(SixLeggedFormPower.AfterPlayerTurnStart))]
internal static class OnLegs
{
    internal static readonly AsyncLocal<Creature?> Now = new();

    private static void Prefix(SixLeggedFormPower __instance, Player player, out Creature? __state)
    {
        __state = Now.Value;
        if (player != __instance.Owner.Player) return;
        Now.Value = __instance.Owner;
        Main.Safe("Legs.Rear", () => Aura.Of(__instance.Owner)?.Rear());
    }

    private static void Postfix(Creature? __state) => Now.Value = __state;

    /// <summary>打中一名敌人，代替默认的斩击特效。</summary>
    internal static bool Stab(Creature me, Creature target)
    {
        var done = false;
        Main.Safe("Legs.Stab", () =>
        {
            if (Stage.Of(target) is not { } n || Aura.Of(me) is not { } aura) return;
            var power = Math.Clamp((float)me.GetPowerAmount<SixLeggedFormPower>() / 8, .3f, 1.4f); var at = Stage.Chest(n) + new Vector2(Stage.R(-26, 26), Stage.R(-18, 24));
            if (aura.Swing(power) is not { } angle) return;
            done = true;
            if (me.Player is { } p) Strike.Wound[p] = at; // 收血的血线从这里抽
            Stage.Play(new Cut { At = at, Floor = Stage.Feet(n).Y, Angle = angle, Power = .9f + .6f * power, PetalCount = 1 });
            Sound.Play("stab", .85f, .1f);
        });
        return done;
    }
}

/// <summary>血河：替她挡下的每一笔，和最后一次还清。</summary>
[HarmonyPatch(typeof(SheIsTheRiverPower))]
internal static class OnRiver
{
    [HarmonyPrefix, HarmonyPatch(nameof(SheIsTheRiverPower.AfterModifyingHpLostAfterOsty))]
    private static void Owe(SheIsTheRiverPower __instance) => Main.Safe("River.Owe", () => Aura.Of(__instance.Owner)?.Splash());

    [HarmonyPrefix, HarmonyPatch(nameof(SheIsTheRiverPower.AfterSideTurnEnd))]
    private static void Due(SheIsTheRiverPower __instance, IEnumerable<Creature> participants, out int __state)
    {
        __state = _due.Value;
        var me = __instance.Owner;
        if (__instance.Amount > 1 || !participants.Contains(me)) return;
        _due.Value = global::Entelechia.Core.Blood.Trace(me.Player);
    }

    [HarmonyPostfix, HarmonyPatch(nameof(SheIsTheRiverPower.AfterSideTurnEnd))]
    private static void Over(int __state) => _due.Value = __state;

    /// <summary>正在还的债。能力先移除，隔一会儿才真的掉血，动效等掉血那一刻。</summary>
    private static readonly AsyncLocal<int> _due = new();

    internal static void Pay(IEnumerable<Creature> targets)
    {
        if (_due.Value is not (> 0 and var debt) || targets.FirstOrDefault() is not { Player: not null } me) return;
        _due.Value = 0;
        Main.Safe("River.Pay", () =>
        {
            if (Stage.Of(me) is not { } n) return;
            foreach (var front in (bool[])[false, true]) Stage.Play(new Payback { Feet = Stage.Feet(n), Chest = Stage.Chest(n), Debt = debt, Front = front }, back: !front);
        });
    }
}

/// <summary>灵与欲的惜别。</summary>
[HarmonyPatch(typeof(PartingOfSoulAndFlesh), "OnPlay")]
internal static class OnParting
{
    internal static readonly AsyncLocal<Parting?> Now = new();

    private static void Prefix(PartingOfSoulAndFlesh __instance, CardPlay play, out Parting? __state)
    {
        __state = Now.Value; Parting? fx = null;
        Main.Safe("Parting", () =>
        {
            var n = Candle.InHand(__instance.Owner).Count;
            if (n > 0 && Stage.Of(__instance.Owner.Creature) is { } me && Stage.Of(play.Target) is { } foe) fx = Stage.Play(new Parting { Total = n, Me = Stage.Chest(me), Foe = Stage.Chest(foe) });
        });
        Now.Value = fx;
    }

    private static void Postfix(Parting? __state, Task __result)
    {
        var fx = Now.Value; Now.Value = __state;
        if (fx != null) _ = Wait();
        async Task Wait() { try { await __result; } catch { /* 游戏自己会处理 */ } Main.Safe("Parting.End", fx!.End); }
    }
}

[HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Exhaust))]
internal static class OnPartingCandle
{
    private static void Prefix(CardModel card)
    {
        if (OnParting.Now.Value is not { Done: false } fx || card is not Candle c) return;
        Main.Safe("Parting.Release", () => { var at = Aura.Of(c.Owner.Creature)?.Flame(c); if (at == null && Stage.Of(c.Owner.Creature) is { } n) at = Stage.Chest(n); if (at is { } p) fx.Release(p); });
    }
}

[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Damage), typeof(PlayerChoiceContext), typeof(IEnumerable<Creature>), typeof(decimal), typeof(ValueProp), typeof(Creature), typeof(CardModel), typeof(CardPlay))]
internal static class OnPartingDamage
{
    private static void Prefix(IEnumerable<Creature>? targets, Creature? dealer, CardModel? cardSource)
    {
        if (targets != null && dealer == null && cardSource == null) OnRiver.Pay(targets);
        if (cardSource is not PartingOfSoulAndFlesh || OnParting.Now.Value is not { Done: false } fx || targets == null) return;
        Main.Safe("Parting.Strike", () => { if (targets.Select(Stage.Of).FirstOrDefault(n => n != null) is { } n) fx.Strike(Stage.Chest(n), Stage.Feet(n).Y); });
    }
}

/// <summary>斩断因缘被消耗。</summary>
[HarmonyPatch(typeof(SeverTies), nameof(SeverTies.AfterCardExhausted))]
internal static class OnSever
{
    /// <summary>默认的血花在第一个 await 之前就放完了，所以只需要拦这一段。</summary>
    internal static bool Now;

    private static void Prefix(SeverTies __instance, CardModel card)
    {
        if (card != __instance || __instance.CombatState is not { } combat) return;
        Main.Safe("Sever", () =>
        {
            var foes = combat.HittableEnemies.Select(Stage.Of).OfType<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>().ToList();
            if (foes.Count == 0 || Stage.Of(__instance.Owner.Creature) is not { } me) return;
            Now = true;
            Stage.Play(new Sever { From = Stage.Chest(me), To = foes.Select(Stage.Chest).ToList(), Floor = Stage.Feet(me).Y });
            foreach (var n in foes) Stage.Play(new Cut { At = Stage.Chest(n), Floor = Stage.Feet(n).Y, Angle = -1.22f, Power = 1.3f, PetalCount = 2 });
        });
    }

    private static void Postfix() => Now = false;
}

/// <summary>玫瑰盛开之处。</summary>
[HarmonyPatch(typeof(WhereRosesBloomPower), "Bloom")]
internal static class OnBloom
{
    private static int _tint;
    private static void Prefix(WhereRosesBloomPower __instance)
    {
        if (CombatManager.Instance.IsOverOrEnding) return;
        Main.Safe("Bloom", () =>
        {
            Aura.Of(__instance.Owner)?.Rose();
            foreach (var n in __instance.CombatState.HittableEnemies.Select(Stage.Of).OfType<MegaCrit.Sts2.Core.Nodes.Combat.NCreature>())
                Stage.Play(new Bloom { At = Stage.Feet(n), Width = Stage.Size(n).X, Tint = _tint++ });
            Sound.Play("bloom", .8f, .08f);
        });
    }
}

/// <summary>隐德来希的牌被消耗时化成花瓣。心烛有自己的熄灭动作，不算。</summary>
[HarmonyPatch]
internal static class OnExhaustVfx
{
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods() => [AccessTools.Method(typeof(NCardExhaustVfx), nameof(NCardExhaustVfx.Create)), AccessTools.Method(typeof(NCardExhaustQuickVfx), nameof(NCardExhaustQuickVfx.Create))];

    private static void Prefix(NCard cardNode) => Main.Safe("Scatter", () =>
    {
        if (cardNode.Model is null or Candle || !Farewell.Mine(cardNode.Model) || Stage.Room?.Ui is not { } ui) return;
        Stage.Play(new Scatter { At = cardNode.GlobalPosition }, on: ui);
    });
}

/// <summary>牌离开消耗牌堆，回到手里或被依次道别打出去。</summary>
[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCardChangedPiles))]
internal static class OnReturn
{
    private static void Prefix(CardModel card, PileType oldPile)
    {
        if (oldPile != PileType.Exhaust || card.Pile?.Type is not (PileType.Hand or PileType.Play) || !Farewell.Mine(card)) return;
        Main.Safe("Regather", () =>
        {
            if (Stage.Room?.Ui is not { } ui || !MegaCrit.Sts2.Core.Context.LocalContext.IsMe(card.Owner.Creature)) return;
            Vector2? Where() => NCard.FindOnTable(card) is { } n && GodotObject.IsInstanceValid(n) && n.IsInsideTree() ? n.GlobalPosition : null;
            Stage.Play(new Regather { From = ui.ExhaustPile.GetGlobalRect().GetCenter(), To = Where }, on: ui);
            if (card is LastLetter or UninvitedGuest && card.Pile?.Type == PileType.Hand) Stage.Play(new Return { To = Where, Guest = card is UninvitedGuest }, on: ui);
        });
    }
}

internal static class Farewell
{
    public static bool Mine(CardModel card) => card.Owner?.Character is global::Entelechia.Character.TheEntelechia;
}
