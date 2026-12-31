using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MiniDashboard.Controls;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Widgets.GitHubWatch;

public partial class GitHubWatchView : UserControl
{
    private Window? _window;
    private BoardCardViewModel? _card;

    public GitHubWatchView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            _window = Window.GetWindow(this);
            if (_window == null) return;
            for (DependencyObject? node = this; node != null; node = VisualTreeHelper.GetParent(node))
            {
                if (node is not WidgetCardView { DataContext: BoardCardViewModel card }) continue;
                _card = card;
                card.PropertyChanged += CardChanged;
                break;
            }
            _window.IsVisibleChanged += VisibilityChanged;
            _window.StateChanged += StateChanged;
            UpdateVisibility();
        };
        Unloaded += (_, _) =>
        {
            if (_card != null) _card.PropertyChanged -= CardChanged;
            if (_window != null)
            {
                _window.IsVisibleChanged -= VisibilityChanged;
                _window.StateChanged -= StateChanged;
            }
            _card = null;
            _window = null;
        };
    }

    private void VisibilityChanged(object sender, DependencyPropertyChangedEventArgs e) => UpdateVisibility();
    private void StateChanged(object? sender, EventArgs e) => UpdateVisibility();
    private void CardChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BoardCardViewModel.IsOnDesktop)) UpdateVisibility();
    }

    // Hide() không nhất thiết gây Unloaded. Thẻ Board vẫn tồn tại khi chuyển ra desktop.
    private void UpdateVisibility()
    {
        if (DataContext is not GitHubWatchViewModel vm || vm.IsDisposed || _card?.IsOnDesktop == true) return;
        if (_window is { IsVisible: true, WindowState: not WindowState.Minimized }) vm.OnShown();
        else vm.OnHidden();
    }
}
