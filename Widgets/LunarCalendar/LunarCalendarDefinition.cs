using Microsoft.Extensions.DependencyInjection;
using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.LunarCalendar;

public sealed class LunarCalendarDefinition : IWidgetDefinition
{
    public string Key => "lunar_calendar";
    public string DisplayName => "Lịch âm";
    public string Icon => "📅";
    public WidgetSize DefaultSize => WidgetSize.Tall;
    public bool AllowMultiple => false;

    public double DesignWidth => 280;
    public double DesignHeight => 400;
    public double MinDesktopWidth => 260;
    public double MinDesktopHeight => 280;

    public const string FirstDay = "firstday";
    public const string ShowVerse = "showverse";
    public const string RemindDays = "reminddays";
    public const string UpcomingCount = "upcomingcount";
    public const string Page = "page";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.List(FirstDay, "Tuần bắt đầu từ", [new("monday", "Thứ hai"), new("sunday", "Chủ nhật")]),
        WidgetInput.YesNo(ShowVerse, "Hiện ca dao, tục ngữ", true),
        WidgetInput.Number(RemindDays, "Nhắc ngày của bạn trước", 7, min: 0, max: 60, step: 1, unit: "ngày",
            hint: "Hiện trên tờ lịch hôm nay. 0 là chỉ nhắc đúng ngày."),
        WidgetInput.Number(UpcomingCount, "Số dòng ngày lễ sắp tới", 5, min: 1, max: 15, step: 1),
        WidgetInput.Number(Page, "Trang đang xem", 0, min: 0, max: LunarCalendarViewModel.PageCount - 1).AsHidden(),
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new LunarCalendarViewModel(instance, services.GetRequiredService<IPersonalDayStore>());
}
