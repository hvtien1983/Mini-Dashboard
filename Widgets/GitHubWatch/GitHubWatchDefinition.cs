using Microsoft.Extensions.DependencyInjection;
using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;
using MiniDashboard.Services;

namespace MiniDashboard.Widgets.GitHubWatch;

public sealed class GitHubWatchDefinition : IWidgetDefinition
{
    public string Key => "github_watch";
    public string DisplayName => "Theo dõi GitHub";
    public string Icon => "🐙";
    public WidgetSize DefaultSize => WidgetSize.Normal;
    public bool AllowMultiple => false;
    public double DesignWidth => 320;
    public double DesignHeight => 360;
    public double MinDesktopWidth => 240;
    public double MinDesktopHeight => 200;

    public const string RefreshMinutes = "refreshminutes";
    public const string NotifyPr = "notifypr";
    public const string NotifyBuild = "notifybuild";
    public const string Background = "background";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.Number(RefreshMinutes, "Làm mới mỗi", 3, min: 1, max: 60, unit: "phút"),
        WidgetInput.YesNo(NotifyPr, "Báo khi có PR mới", true),
        WidgetInput.YesNo(NotifyBuild, "Báo khi build lỗi", true),
        WidgetInput.YesNo(Background, "Vẫn theo dõi khi Dashboard đang ẩn", true,
            hint: "Khi ẩn, khoảng cách giữa hai lần tải ít nhất 5 phút.")
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
    {
        var vm = new GitHubWatchViewModel(instance, services.GetRequiredService<IGitHubWatchStore>(),
            services.GetRequiredService<IGitCredentialSource>(), services.GetRequiredService<GitHubClient>(),
            services.GetRequiredService<INotificationService>());
        vm.StartWatching();
        return vm;
    }
}
