using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using MiniDashboard.Core;
using MiniDashboard.Helpers;
using MiniDashboard.Services;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Views;

public partial class WidgetSettingsWindow : Window
{
    private static readonly Dictionary<WidgetViewModelBase, WidgetSettingsWindow> Open = [];

    /// <summary>Mở cửa sổ cài đặt cạnh cửa sổ đang chứa widget. Mỗi widget một cửa sổ; đang mở rồi thì đưa lên trước.</summary>
    public static void ShowFor(WidgetViewModelBase? widget, Window? anchor)
    {
        if (widget is null || widget.IsDisposed || !widget.HasSettings) return;
        if (Open.TryGetValue(widget, out var existing)) { existing.Activate(); return; }

        var registry = App.Services?.GetService(typeof(WidgetRegistry)) as WidgetRegistry;
        var name = registry?.Find(widget.Instance.WidgetKey)?.DisplayName ?? widget.Instance.WidgetKey;
        var viewModel = new WidgetSettingsViewModel($"Cài đặt {name}", widget.Settings);
        var window = new WidgetSettingsWindow { DataContext = viewModel };

        if (anchor is not null)
        {
            // Cửa sổ widget trên desktop luôn nằm dưới cùng nên không làm Owner được
            if (anchor is MainWindow) window.Owner = anchor;
            WindowPlacement.PlaceBeside(window, anchor);
            window.Loaded += (_, _) => WindowPlacement.KeepOnScreen(window, anchor);
        }

        widget.Disposed += window.Close;
        window.Closed += (_, _) =>
        {
            widget.Disposed -= window.Close;
            Open.Remove(widget);
            viewModel.Dispose();
        };

        Open[widget] = window;
        window.Show();
        window.Activate();
    }

    private WidgetSettingsWindow() => InitializeComponent();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.OriginalSource is TextBox) CommitPendingEdits(this);
        else if (e.Key == Key.Escape && e.OriginalSource is not ComboBox and not ComboBoxItem) Close();
    }

    private void PickColor_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is ColorInputViewModel input
            && ColorDialog.Show(this, input.Value) is { } color)
            input.Value = color;
    }

    // Ô chữ chỉ ghi khi rời ô, thanh trượt ghi trễ 250ms: đóng cửa sổ ngay thì vẫn phải nhận giá trị cuối.
    protected override void OnClosing(CancelEventArgs e)
    {
        CommitPendingEdits(this);
        base.OnClosing(e);
    }

    private static void CommitPendingEdits(DependencyObject parent)
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            BindingExpression? binding = child switch
            {
                TextBox box => box.GetBindingExpression(TextBox.TextProperty),
                Slider slider => slider.GetBindingExpression(RangeBase.ValueProperty),
                _ => null
            };
            if (binding is { IsDirty: true }) binding.UpdateSource();
            CommitPendingEdits(child);
        }
    }
}
