using BaseLib.Config;

namespace Entelechia;

public enum FigureStyle { Arknights, Chibi }

/// <summary>模组设置，只影响本机画面。BaseLib 自动存盘并生成界面；装了 RitsuLib 时，它会把同一份设置也放进自己的设置页。</summary>
public sealed class Settings : SimpleModConfig
{
    [ConfigHoverTip]
    public static FigureStyle Figure { get; set; } = FigureStyle.Arknights;
}
