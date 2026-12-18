using System.Windows;

namespace MiniDashboard.Core;

public static class BoardMetrics
{
    public static readonly Thickness CardContentPadding = new(8, 0, 8, 8);

    public const double Compact = 160;
    public const double Normal = 260;
    public const double Tall = 400;
    public const double Fill = 400;

    public static double For(MiniDashboard.Models.WidgetSize size) => size switch
    {
        MiniDashboard.Models.WidgetSize.Compact => Compact,
        MiniDashboard.Models.WidgetSize.Normal => Normal,
        MiniDashboard.Models.WidgetSize.Tall => Tall,
        MiniDashboard.Models.WidgetSize.Fill => Fill,
        _ => Normal
    };
}
