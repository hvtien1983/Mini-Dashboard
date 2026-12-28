using Microsoft.Extensions.DependencyInjection;
using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.AiQuota;

public sealed class AiQuotaDefinition : IWidgetDefinition
{
    public string Key => "ai_quota";
    public string DisplayName => "Hạn mức AI";
    public string Icon => "🤖";
    public WidgetSize DefaultSize => WidgetSize.Normal;
    public bool AllowMultiple => false;
    public double DesignWidth => 280;
    public double DesignHeight => 280;

    public const string RefreshMinutes = "refreshminutes";
    public const string Display = "display";
    public const string DisplayUsed = "used";
    public const string DisplayLeft = "left";
    public const string WarnPercent = "warnpercent";
    public const string ShowClaude = "showclaude";
    public const string ShowCodex = "showcodex";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.List(Display, "Hiển thị", [new(DisplayUsed, "Phần đã dùng"), new(DisplayLeft, "Phần còn lại")]),
        WidgetInput.Number(WarnPercent, "Đổi màu cảnh báo khi đã dùng", 80, min: 50, max: 100, step: 5, unit: "%"),
        WidgetInput.Number(RefreshMinutes, "Làm mới mỗi", 5, min: 1, max: 60, unit: "phút"),
        WidgetInput.YesNo(ShowClaude, "Hiện Claude", true),
        WidgetInput.YesNo(ShowCodex, "Hiện Codex", true),
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new AiQuotaViewModel(instance,
            services.GetRequiredService<ClaudeQuotaSource>(), services.GetRequiredService<CodexQuotaSource>());
}
