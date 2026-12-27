using HarmonyLib;

namespace EntelechiaFX;

/// <summary>卡牌动效：只加画面和音效，不改规则。开关是 <see cref="Entelechia.Settings.Effects"/>。</summary>
internal static class Main
{
    public static readonly MegaCrit.Sts2.Core.Logging.Logger Log = new("EntelechiaFX", MegaCrit.Sts2.Core.Logging.LogType.Generic);

    /// <summary>逐个挂补丁。哪个挂不上只少那一样动效，玩法和其余动效照常。</summary>
    public static void Initialize()
    {
        var harmony = new Harmony("entelechia.fx"); var failed = 0;
        foreach (var type in Entelechia.Main.Patches(effects: true))
            try { harmony.CreateClassProcessor(type).Patch(); }
            catch (Exception e) { failed++; Log.Error($"{type.Name} 没挂上：{e}"); }
        Log.Info(failed == 0 ? "动效已就绪。" : $"动效有 {failed} 处没挂上。");
    }

    /// <summary>动效出错只记一次日志，绝不能打断战斗。</summary>
    public static void Safe(string what, Action run)
    {
        try { run(); }
        catch (Exception e) { if (Reported.Add(what)) Log.Error($"{what}: {e}"); }
    }
    private static readonly HashSet<string> Reported = [];
}
