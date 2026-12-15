using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniDashboard.Core;
using MiniDashboard.Data;
using MiniDashboard.Helpers;
using MiniDashboard.Models;
using MiniDashboard.Services;
using MiniDashboard.ViewModels;
using MiniDashboard.Widgets.Clock;
using MiniDashboard.Widgets.KoiPond;
using MiniDashboard.Widgets.GmailInbox;
using MiniDashboard.Widgets.Weather;
using MiniDashboard.Widgets.SysMonitor;

namespace MiniDashboard;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    private TrayService? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            AppPaths.EnsureDirectories();

            var sc = new ServiceCollection();
            sc.AddDbContextFactory<AppDbContext>(o => o.UseSqlite($"Data Source={AppPaths.DbPath}"));
            sc.AddSingleton<ITickService, TickService>();
            sc.AddSingleton<WidgetRegistry>();
            sc.AddSingleton<IAppSettingsStore, AppSettingsStore>();
            sc.AddSingleton<LayoutViewModel>();
            sc.AddSingleton<MainViewModel>();
            sc.AddSingleton<Views.MainWindow>();
            sc.AddSingleton<IWidgetDefinition, ClockDefinition>();
            sc.AddSingleton<IWidgetDefinition, KoiPondDefinition>();
            sc.AddSingleton<IThemeService, ThemeService>();

            sc.AddSingleton<GmailOAuthService>();
            sc.AddSingleton<IGmailAuthService>(sp => sp.GetRequiredService<GmailOAuthService>());
            sc.AddSingleton<IGmailFeedSource, GmailApiFeedSource>();
            sc.AddSingleton<IWidgetDefinition, GmailInboxDefinition>();
            sc.AddSingleton<IWidgetDefinition, WeatherDefinition>();
            sc.AddSingleton<IWidgetDefinition, SysMonitorDefinition>();
            
            sc.AddTransient<SettingsViewModel>();
            Services = sc.BuildServiceProvider();

            DbInitializer.Initialize(Services.GetRequiredService<IDbContextFactory<AppDbContext>>());

            var themeService = (ThemeService)Services.GetRequiredService<IThemeService>();
            themeService.Load();

            var settingsStore = Services.GetRequiredService<IAppSettingsStore>();
            var settings = new AppSettings
            {
                ThemeId = settingsStore.Get("ui.theme") ?? "indigo",
                BgOpacity = int.TryParse(settingsStore.Get("ui.opacity"), out var opacity) ? opacity : 100
            };
            themeService.ApplyTheme(settings.ThemeId, settings.BgOpacity);

            Services.GetRequiredService<LayoutViewModel>().Load();

            var window = Services.GetRequiredService<Views.MainWindow>();
            MainWindow = window;
            window.Show();

            _tray = new TrayService(window);
            _tray.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "Mini Dashboard - lỗi khởi động",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        (Services as IDisposable)?.Dispose();
        base.OnExit(e);
    }
}