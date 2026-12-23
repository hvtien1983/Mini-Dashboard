using System.Windows;
using System.Windows.Controls;
using Hardcodet.Wpf.TaskbarNotification;
using MiniDashboard.Helpers;
using MiniDashboard.Services;

namespace MiniDashboard.Services;

public sealed class TrayService : IDisposable
{
    private readonly Window _window;
    private readonly DesktopHostService _desktop;
    private TaskbarIcon? _icon;

    public TrayService(Window window, DesktopHostService desktop)
    {
        _window = window;
        _desktop = desktop;
    }

    public void Initialize()
    {
        var menu = new ContextMenu();

        var toggle = new MenuItem { Header = "Hiện / Ẩn" };
        toggle.Click += (_, _) => Toggle();

        var exit = new MenuItem { Header = "Thoát" };
        exit.Click += (_, _) => _window.Close();

        var returnAll = new MenuItem { Header = "Đưa tất cả về Dashboard" };
        returnAll.Click += (_, _) =>
        {
            var board = App.Services?.GetService(typeof(MiniDashboard.ViewModels.MainViewModel)) as MiniDashboard.ViewModels.MainViewModel;
            if (board?.Board is not null)
                _desktop.ReturnAll(board.Board.Cards);
        };

        menu.Items.Add(toggle);
        menu.Items.Add(returnAll);
        menu.Items.Add(new Separator());
        menu.Items.Add(exit);

        _icon = new TaskbarIcon
        {
            Icon = IconFactory.CreateTrayIcon(),
            ToolTipText = "Mini Dashboard",
            ContextMenu = menu
        };
        _icon.TrayMouseDoubleClick += (_, _) => ShowWindow();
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
        _icon?.Dispose();
        _icon = null;
    }
}

