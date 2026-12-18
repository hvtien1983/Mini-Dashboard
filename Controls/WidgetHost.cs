using System.Windows;

namespace MiniDashboard.Controls;

public static class WidgetHost
{
    public static readonly DependencyProperty IsInCardProperty =
        DependencyProperty.RegisterAttached(
            "IsInCard",
            typeof(bool),
            typeof(WidgetHost),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetIsInCard(DependencyObject d) => (bool)d.GetValue(IsInCardProperty);

    public static void SetIsInCard(DependencyObject d, bool value) => d.SetValue(IsInCardProperty, value);
}
