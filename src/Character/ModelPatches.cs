using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace Entelechia.Character;

/// <summary>商店里的角色：原版默认第一个子节点是 Spine，静态图会抛异常，放弃本局时会打断结算画面。</summary>
[HarmonyPatch(typeof(NMerchantCharacter))]
internal static class ShopModel
{
    private const float Scale = 1.1f / 0.8f; // shop.png 与战斗帧的烘焙倍率之比

    private static Sprite2D? Ours(Node n) => n.GetChildCount() > 0 && n.GetChild(0) is Sprite2D s && s.Texture?.ResourcePath == Main.Image("model/shop") ? s : null;

    [HarmonyPrefix, HarmonyPatch(nameof(NMerchantCharacter._Ready))]
    private static bool Ready(NMerchantCharacter __instance) => Ours(__instance) == null;

    [HarmonyPrefix, HarmonyPatch(nameof(NMerchantCharacter.PlayAnimation))]
    private static bool Play(NMerchantCharacter __instance, string anim)
    {
        if (Ours(__instance) is not { } still) return true;
        if (anim == "die" && still.Visible)
        {
            still.Visible = false;
            var sprite = Model.Sprite("Die");
            sprite.Scale = Vector2.One * Scale;
            __instance.AddChild(sprite);
        }
        return false;
    }
}

/// <summary>不在战斗中结束本局时，结算画面会新建一个角色并只给 Spine 播倒下动作，这里补上。</summary>
[HarmonyPatch(typeof(NGameOverScreen), "MoveCreaturesToDifferentLayerAndDisableUi")]
internal static class GameOverModel
{
    private static void Postfix(Control ____creatureContainer)
    {
        if (NCombatRoom.Instance != null) return;
        foreach (var v in ____creatureContainer.GetChildren().OfType<NCreatureVisuals>())
            Model.Find(v)?.Play("Die");
    }
}
