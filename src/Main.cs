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
        BaseLib.Config.ModConfigRegistry.Register(ModId, new Settings());
        // 动效的补丁由它自己挂：那边出错不能连累玩法
        var harmony = new Harmony("entelechia");
        foreach (var type in Patches(effects: false)) harmony.CreateClassProcessor(type).Patch();
        EntelechiaFX.Main.Initialize();
        Log.Info("好久不见。");
    }

    /// <summary>补丁类，玩法和动效分开。只要带 [HarmonyPatch] 的：Harmony 会把普通类里叫 Prepare 的方法也当成自己的。</summary>
    internal static IEnumerable<Type> Patches(bool effects) =>
        AccessTools.GetTypesFromAssembly(typeof(Main).Assembly).Where(t => t.IsDefined(typeof(HarmonyPatch), false) && t.Namespace == nameof(EntelechiaFX) == effects);
}
