using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace Entelechia;

[ModInitializer("Initialize")]
public static class Main
{
    public const string ModId = "Entelechia";

    public static readonly MegaCrit.Sts2.Core.Logging.Logger Log = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static string Image(string relative) => $"res://{ModId}/images/{relative}.png";

    // 卡牌、能力、遗物由 BaseLib 自动注册，这里只需要挂补丁。
    public static void Initialize()
    {
        // 只有一种外观可用时不放设置项
        if (Character.Model.HasArknights) BaseLib.Config.ModConfigRegistry.Register(ModId, new Settings());
        new Harmony("entelechia").PatchAll(typeof(Main).Assembly);
        Log.Info("好久不见。");
    }
}
