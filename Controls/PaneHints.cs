using System.Windows;

namespace MiniDashboard.Controls;

/// <summary>Đánh dấu ViewModel của widget muốn lấp đầy ô chứa thay vì bị scale.</summary>
public interface IFillPaneWidget { }

public static class PaneHints
{
    /// <summary>
    /// True: widget lấp đầy ô chứa (100% rộng/cao, không scale).
    /// False (mặc định): widget giữ kích thước thiết kế và được scale như cũ.
    /// </summary>
    public static readonly DependencyProperty FillPaneProperty =
        DependencyProperty.RegisterAttached(
            "FillPane",
            typeof(bool),
            typeof(PaneHints),
            new PropertyMetadata(false));

    public static bool GetFillPane(DependencyObject d) => (bool)d.GetValue(FillPaneProperty);

    public static void SetFillPane(DependencyObject d, bool value) => d.SetValue(FillPaneProperty, value);
}