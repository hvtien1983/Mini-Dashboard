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
using MiniDashboard.Widgets.LunarCalendar;
using MiniDashboard.Widgets.GmailInbox;
using MiniDashboard.Widgets.GitHubWatch;
using MiniDashboard.Widgets.Weather;
using MiniDashboard.Widgets.SysMonitor;
using MiniDashboard.Widgets.YouTubeAudio;
using MiniDashboard.Widgets.Notes;
using MiniDashboard.Widgets.AiQuota;
using MiniDashboard.Widgets.Launcher;
using MiniDashboard.Widgets.ClipboardHistory;
namespace MiniDashboard;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    private TrayService? _tray;
    private SingleInstance? _single;
    protected override void OnStartup(StartupEventArgs e)
    {
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        StartupTrace.Mark("App.OnStartup begin");
        base.OnStartup(e);
        _single = SingleInstance.TryAcquire();
        if (_single is null) { Shutdown(); return; }

        // khi Windows tự chạy app, thư mục hiện hành là System32
        System.IO.Directory.SetCurrentDirectory(AppContext.BaseDirectory);

        try
        {
            StartupTrace.Mark("DI configuration begin");
            AppPaths.EnsureDirectories();

            var sc = new ServiceCollection();
            sc.AddDbContextFactory<AppDbContext>(o => o.UseSqlite($"Data Source={AppPaths.DbPath}"));
            sc.AddSingleton<ITickService, TickService>();
            sc.AddSingleton<WidgetRegistry>();
            sc.AddSingleton<IAppSettingsStore, AppSettingsStore>();
            sc.AddSingleton<LayoutViewModel>();
            sc.AddSingleton<MainViewModel>(sp => new MainViewModel(
            sp.GetRequiredService<LayoutViewModel>(),
            sp.GetRequiredService<WidgetRegistry>(),
            sp.GetRequiredService<IAppSettingsStore>(),
            sp.GetRequiredService<ITickService>()));
            sc.AddSingleton<Views.MainWindow>();
            sc.AddSingleton<IWidgetDefinition, ClockDefinition>();
            sc.AddSingleton<IWidgetDefinition, KoiPondDefinition>();
            sc.AddSingleton<IPersonalDayStore, PersonalDayStore>();
            sc.AddSingleton<IWidgetDefinition, LunarCalendarDefinition>();
            sc.AddSingleton<IThemeService, ThemeService>();

            sc.AddSingleton<GmailOAuthService>();
            sc.AddSingleton<IGmailAuthService>(sp => sp.GetRequiredService<GmailOAuthService>());
            sc.AddSingleton<IGmailFeedSource, GmailApiFeedSource>();
            sc.AddSingleton<IWidgetDefinition, GmailInboxDefinition>();
            sc.AddSingleton<INotificationService>(new TrayNotifications(() => _tray));
            sc.AddSingleton<IGitHubWatchStore, GitHubWatchStore>();
            sc.AddSingleton<IGitCredentialSource, GitCredentialSource>();
            sc.AddSingleton<GitHubClient>();
            sc.AddSingleton<IWidgetDefinition, GitHubWatchDefinition>();
            sc.AddSingleton<IWidgetDefinition, WeatherDefinition>();
            sc.AddSingleton<IWidgetDefinition, SysMonitorDefinition>();
            sc.AddSingleton<IWidgetDefinition, YouTubeAudioDefinition>();
            sc.AddSingleton<INotesStore, NotesStore>();
            sc.AddSingleton<IWidgetDefinition, NotesDefinition>();
            sc.AddSingleton<ClaudeQuotaSource>();
            sc.AddSingleton<CodexQuotaSource>();
            sc.AddSingleton<IWidgetDefinition, AiQuotaDefinition>();
            sc.AddSingleton<ILauncherStore, LauncherStore>();
            sc.AddSingleton<ILauncherRunner, LauncherRunner>();
            sc.AddSingleton<ILauncherShell, ShellInterop>();
            sc.AddSingleton<IWidgetDefinition, LauncherDefinition>();
            sc.AddSingleton<IWidgetDefinition, ClipboardDefinition>();

            sc.AddSingleton<DesktopHostService>();

            sc.AddTransient<SettingsViewModel>();
            Services = sc.BuildServiceProvider();
            StartupTrace.Mark("DI configuration end");

            StartupTrace.Mark("DB migration begin");
            DbInitializer.Initialize(Services.GetRequiredService<IDbContextFactory<AppDbContext>>());
            StartupTrace.Mark("DB migration end");

            StartupTrace.Mark("Theme begin");

            var themeService = (ThemeService)Services.GetRequiredService<IThemeService>();
            themeService.Load();

            var settingsStore = Services.GetRequiredService<IAppSettingsStore>();
            var settings = new AppSettings
            {
                ThemeId = settingsStore.Get("ui.theme") ?? "indigo",
                BgOpacity = int.TryParse(settingsStore.Get("ui.opacity"), out var opacity) ? opacity : 100,
                LayoutMode = settingsStore.Get("layout.mode") ?? "pane"
            };
            themeService.ApplyTheme(settings.ThemeId, settings.BgOpacity);
            StartupTrace.Mark("Theme end");

            StartupTrace.Mark("Layout load begin");
            Services.GetRequiredService<LayoutViewModel>().Load();
            StartupTrace.Mark("Layout load end");

            StartupTrace.Mark("MainWindow create begin");
            var window = Services.GetRequiredService<Views.MainWindow>();
            StartupTrace.Mark("MainWindow create end");
            MainWindow = window;

            var desktop = Services.GetRequiredService<DesktopHostService>();
            window.Closing += (_, args) =>
            {
                if (!args.Cancel) desktop.PrepareShutdown();
            };

            //StartupTrace.Mark("MainWindow Show begin");
            //window.Show();
            // tạo sẵn cửa sổ nhưng không hiện: app nằm ở tray
            new System.Windows.Interop.WindowInteropHelper(window).EnsureHandle();
            _single.OnActivate(() => Dispatcher.BeginInvoke(() =>
            {
                window.Show();
                window.WindowState = WindowState.Normal;
                window.Activate();
            }));

            //StartupTrace.Mark("MainWindow Show end");

            _tray = new TrayService(window, Services.GetRequiredService<DesktopHostService>());
            _tray.Initialize();
            StartupTrace.Mark("Tray initialize end");
            StartupTrace.Mark("App.OnStartup end");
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
        try { Services.GetRequiredService<DesktopHostService>().CloseAll(); } catch { }
        _tray?.Dispose();
        try { Services.GetRequiredService<MainViewModel>().Board.Dispose(); } catch { }
        (Services as IDisposable)?.Dispose();
        _single?.Dispose();
        base.OnExit(e);
    }
}



