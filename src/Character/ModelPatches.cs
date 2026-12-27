using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Runs;

namespace Entelechia.Character;

/// <summary>场景文件里只放一张占位图（决定点击范围），进入房间时换成会动的小人。</summary>
internal static class Stand
{
    public static Sprite2D? Find(Node parent, string scene) =>
        parent.GetChildren().OfType<Sprite2D>().FirstOrDefault(s => s.Texture is PlaceholderTexture2D t && t.ResourcePath.StartsWith("res://Entelechia/scenes/" + scene));
}

/// <summary>火堆旁：坐在木头上逗小蝙蝠。按木头的位置摆，点击范围跟着挪。</summary>
[HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready))]
internal static class RestModel
{
    private static void Postfix(NRestSiteCharacter __instance)
    {
        // 放在 ControlRoot 里，联机时右侧的角色会连同它一起翻转，面向火堆
        if (__instance.GetNodeOrNull("ControlRoot") is not { } root || Stand.Find(root, "rest") is not { } stand) return;
        stand.Visible = false;
        var sprite = Model.Sprite("Sit", offset: true);
        sprite.Scale = Vector2.One * 2.05f; sprite.Position = new(0, 83);
        root.AddChild(sprite);
        foreach (var name in new[] { "%Hitbox", "%SelectionReticle", "%ThoughtBubbleLeft", "%ThoughtBubbleRight" })
            if (__instance.GetNodeOrNull<Control>(name) is { } part) part.Position += new Vector2(0, -155);
    }
}

/// <summary>商店里的角色：原版默认第一个子节点是 Spine，别的会抛异常，放弃本局时会打断结算画面。</summary>
[HarmonyPatch(typeof(NMerchantCharacter))]
internal static class ShopModel
{
    private const float Scale = 1.1f / Model.Scale;

    [HarmonyPrefix, HarmonyPatch(nameof(NMerchantCharacter._Ready))]
    private static bool Ready(NMerchantCharacter __instance)
    {
        if (Stand.Find(__instance, "shop") is not { } stand) return true;
        stand.Visible = false;
        var together = RunManager.Instance.DebugOnlyGetState()?.Players.Count > 1;
        var sprite = Model.Sprite(together ? "BrowseTogether" : "Browse", offset: together);
        sprite.Scale = Vector2.One * Scale;
        __instance.AddChild(sprite);
        return false;
    }

    [HarmonyPrefix, HarmonyPatch(nameof(NMerchantCharacter.PlayAnimation))]
    private static bool Play(NMerchantCharacter __instance, string anim)
    {
        if (Stand.Find(__instance, "shop") == null) return true;
        if (anim == "die") __instance.GetChildren().OfType<AnimatedSprite2D>().FirstOrDefault()?.Play("Die");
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
