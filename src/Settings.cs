using BaseLib.Config;

namespace Entelechia;

public enum FigureStyle { Arknights, Chibi }

/// <summary>模组设置，只影响本机画面。BaseLib 自动存盘并生成界面；装了 RitsuLib 时，它会把同一份设置也放进自己的设置页。</summary>
public sealed class Settings : SimpleModConfig
{
    /// <summary>没有方舟素材时只有 Q 版，不显示这一项。</summary>
    public static bool HasArknights => Character.Model.HasArknights;

    [ConfigHoverTip, ConfigVisibleIf(nameof(HasArknights))]
    public static FigureStyle Figure { get; set; } = FigureStyle.Arknights;

    /// <summary>卡牌动效。关掉后回到游戏自带的特效，战斗中也马上生效。</summary>
    [ConfigHoverTip]
    public static bool Effects { get; set; } = true;

    /// <summary>动效自带音效的音量，百分比。</summary>
    [ConfigHoverTip, ConfigSlider(0, 100, 5, Format = "{0:0}%"), ConfigVisibleIf(nameof(Effects))]
    public static float EffectVolume { get; set; } = 80;
}
