using System.Windows;
using MiniDashboard.Services;

namespace MiniDashboard;

public partial class App : Application
{
    private TrayService? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var window = new Views.MainWindow();
        MainWindow = window;
        window.Show();

        _tray = new TrayService(window);
        _tray.Initialize();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        base.OnExit(e);
    }
}
