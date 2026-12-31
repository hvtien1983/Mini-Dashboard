using System.Windows;
using System.Windows.Controls;
using Hardcodet.Wpf.TaskbarNotification;
using MiniDashboard.Helpers;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Services;

public sealed class TrayService : IDisposable
{
    private readonly Window _window;
    private readonly DesktopHostService _desktop;
    private TaskbarIcon? _icon;
    private Action? _balloonClick;

    public TrayService(Window window, DesktopHostService desktop)
    {
        _window = window;
        _desktop = desktop;
    }

    public void Initialize()
    {
        var toggle = new MenuItem { Header = "Hiện / Ẩn" };
        toggle.Click += (_, _) => Toggle();

        var returnAll = new MenuItem { Header = "Đưa tất cả về Dashboard" };
        returnAll.Click += (_, _) =>
        {
            var main = App.Services?.GetService(typeof(MainViewModel)) as MainViewModel;
            if (main?.Board is not null)
                _desktop.ReturnAll(main.Board.Cards);
        };

        var settings = new MenuItem { Header = "Cài đặt" };
        settings.Click += (_, _) => (_window as Views.MainWindow)?.ShowSettings();

        // var autoStart = new MenuItem { Header = "Khởi động cùng Windows", IsCheckable = true };
        // autoStart.Click += (_, _) => AutoStart.Set(autoStart.IsChecked);

        var exit = new MenuItem { Header = "Thoát" };
        exit.Click += (_, _) => _window.Close();

        var menu = new ContextMenu();
        menu.Items.Add(toggle);
        menu.Items.Add(returnAll);
        menu.Items.Add(new Separator());
        menu.Items.Add(settings);
        // menu.Items.Add(autoStart);
        menu.Items.Add(new Separator());
        menu.Items.Add(exit);
        // menu.Opened += (_, _) => autoStart.IsChecked = AutoStart.IsEnabled;

        _icon = new TaskbarIcon
        {
            Icon = IconFactory.CreateTrayIcon(),
            ToolTipText = "Mini Dashboard",
            ContextMenu = menu
        };
        _icon.TrayMouseDoubleClick += (_, _) => ShowWindow();
        _icon.TrayBalloonTipClicked += (_, _) =>
        {
            var click = _balloonClick;
            _balloonClick = null;
            click?.Invoke();
        };
    }

    internal void ShowNotification(string title, string message, Action onClick)
    {
        if (_icon == null) return;
        _icon.ShowBalloonTip(title, message, BalloonIcon.Info);
        _balloonClick = onClick;
    }

    public void ShowWindow()
    {
        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
            _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void Toggle()
    {
        if (_window.IsVisible) _window.Hide();
        else ShowWindow();
    }

    public void Dispose()
    {
        _balloonClick = null;
        _icon?.Dispose();
        _icon = null;
    }
}