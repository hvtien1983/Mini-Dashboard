using MiniDashboard.Models;

namespace MiniDashboard.Widgets.LunarCalendar;

/// <summary>Một ô trong lịch tháng.</summary>
public sealed record MonthCell(
    AlmanacDay Day, bool IsToday, bool IsOtherMonth, bool HasPersonal, string LunarText, string ToolTip)
{
    public string SolarText => Day.SolarDayText;
    public bool IsRedDay => Day.IsRedDay;
    public bool HasHoliday => Day.IsHoliday;

    /// <summary>Mùng 1 và rằm được làm nổi.</summary>
    public bool IsLunarMark => Day.Lunar.Day is 1 or 15;
}

/// <summary>Một dòng "nhãn: giá trị" trong chi tiết ngày.</summary>
public sealed record DetailRow(string Label, string Value);

/// <summary>Một dòng trong danh sách ngày lễ sắp tới.</summary>
public sealed record UpcomingDay(DateOnly Date, string Name, string LeftText, bool IsPersonal)
{
    public string DateText => $"{AlmanacDay.Weekday(Date)}, {Date:dd/MM}";
}

/// <summary>Một dòng trong danh sách ngày tự thêm.</summary>
public sealed record PersonalDayItem(PersonalDay Source, DateOnly Next, string Caption, string LeftText, bool IsToday)
{
    public string Title => Source.Title;
    public string Icon => PersonalDayTexts.Icon(Source.Kind);
    public string NextText => Next.ToString("dd/MM/yyyy");
    public string? ToolTip => Source.Note.Length > 0 ? Source.Note : null;
}

public static class PersonalDayTexts
{
    /// <summary>Theo đúng thứ tự của PersonalDayKind.</summary>
    public static IReadOnlyList<string> Kinds { get; } = ["Giỗ", "Sinh nhật", "Kỷ niệm", "Khác"];

    public static string Icon(PersonalDayKind kind) => kind switch
    {
        PersonalDayKind.Memorial => "🕯",
        PersonalDayKind.Birthday => "🎂",
        PersonalDayKind.Anniversary => "❤",
        _ => "📌"
    };

    public static string DaysLeft(int days) => days switch
    {
        0 => "hôm nay",
        1 => "ngày mai",
        _ => $"còn {days} ngày"
    };

    /// <summary>Tên kèm số lần, ví dụ "Ông nội (giỗ lần thứ 5)".</summary>
    public static string WithCount(PersonalDay day, DateOnly occurrence)
    {
        var count = PersonalDayRules.CountText(day, occurrence);
        return count.Length > 0 ? $"{day.Title} ({count})" : day.Title;
    }
}
