using Entelechia.Character;
using HarmonyLib;
using MegaCrit.Sts2.Core.Saves;

namespace Entelechia.Core;

/// <summary>直接开放进阶 10。只在低于 10 时抬升一次，之后玩家自己选的等级照常记住。</summary>
[HarmonyPatch(typeof(ProgressState), nameof(ProgressState.GetOrCreateCharacterStats))]
internal static class OpenAscension
{
    private const int Level = 10;

    private static void Postfix(ModelId characterId, CharacterStats __result)
    {
        if (characterId == ModelDb.GetId<TheEntelechia>() && __result.MaxAscension < Level)
            __result.MaxAscension = __result.PreferredAscension = Level;
    }
}

/// <summary>
/// 攻击命中收血时跳过游戏命令末尾的停顿，数值和钩子照常。
/// 拦最底层的 Wait：只拦 CustomScaledWait 时有一处不生效。
/// </summary>
[HarmonyPatch(typeof(Cmd), nameof(Cmd.Wait), typeof(float), typeof(CancellationToken), typeof(bool))]
internal static class SkipPause
{
    /// <summary>只在当前异步流程里有效。</summary>
    internal static readonly AsyncLocal<bool> Active = new();

    private static bool Prefix(ref Task __result)
    {
        if (!Active.Value) return true;
        __result = Task.CompletedTask;
        return false;
    }
}

/// <summary>
/// 卡牌百科里直接显示隐德来希的全部卡牌，不用先在局内见过。
/// 只改读取时的结果，不写进存档；其他角色的牌照旧。
/// </summary>
[HarmonyPatch(typeof(ProgressState), nameof(ProgressState.DiscoveredCards), MethodType.Getter)]
internal static class RevealCards
{
    private static IReadOnlySet<ModelId>? _source, _shown;
    private static int _count;

    private static void Postfix(ref IReadOnlySet<ModelId> __result)
    {
        // 百科搜索时每张牌都会读一次，所以缓存
        if (_shown == null || !ReferenceEquals(_source, __result) || _count != __result.Count)
        {
            (_source, _count) = (__result, __result.Count);
            _shown = __result.Concat(ModelDb.CardPool<EntelechiaCardPool>().AllCards.Select(c => c.Id)).ToHashSet();
        }
        __result = _shown;
    }
}
