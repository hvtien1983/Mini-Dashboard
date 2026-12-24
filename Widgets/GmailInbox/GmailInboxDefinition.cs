using Microsoft.Extensions.DependencyInjection;
using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.GmailInbox;

public sealed class GmailInboxDefinition : IWidgetDefinition
{
    public string Key => "gmail_inbox";
    public string DisplayName => "Gmail";
    public string Icon => "✉️";
    public WidgetSize DefaultSize => WidgetSize.Tall;
    public bool AllowMultiple => false;
    public double DesignWidth => 320;
    public double DesignHeight => 360;
    public double MinDesktopWidth => 240;
    public double MinDesktopHeight => 240;

    public const string IgnoreSpam = "ignorespam";
    public const string NotifyOnNewMail = "notifyonnewmail";
    public const string MaxItems = "maxitems";
    public const string PollInterval = "pollintervalseconds";
    public const string WatchedLabel = "watchedlabelorfolder";
    public const string LastSeenMessage = "lastseenmessageid";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.Number(MaxItems, "Số thư hiển thị", 10, min: 3, max: 30, unit: "thư"),
        WidgetInput.Number(PollInterval, "Kiểm tra thư mỗi", 60, min: 15, max: 600, step: 15, unit: "giây"),
        WidgetInput.YesNo(NotifyOnNewMail, "Hiện thông báo khi có thư mới", true),
        WidgetInput.YesNo(IgnoreSpam, "Bỏ qua thư rác", true),
        // Nhãn được chọn ngay trong widget vì danh sách lấy từ tài khoản Gmail
        WidgetInput.Text(WatchedLabel, "Mục/Nhãn", "INBOX").AsHidden(),
        WidgetInput.Text(LastSeenMessage, "Thư mới nhất đã thấy").AsHidden(),
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
    {
        var feedSource = services.GetService<IGmailFeedSource>();
        var authService = services.GetService<IGmailAuthService>();
        return new GmailInboxViewModel(instance, feedSource, authService);
    }
}