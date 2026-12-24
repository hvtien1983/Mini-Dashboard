using MiniDashboard.Models;

namespace MiniDashboard.Widgets.LunarCalendar;

/// <summary>Tính ngày rơi vào của các ngày tự thêm.</summary>
public static class PersonalDayRules
{
    /// <summary>
    /// Ngày rơi vào trong một năm (năm âm nếu là ngày âm). Tháng không đủ ngày thì lấy ngày cuối tháng:
    /// 30 âm ở tháng thiếu thành 29, 29/2 ở năm không nhuận thành 28/2. Tháng nhuận không tính.
    /// </summary>
    public static DateOnly DateInYear(PersonalDay day, int year) => day.IsLunar
        ? LunarMath.ToSolar(day.Day, day.Month, year)
        : new DateOnly(year, day.Month, Math.Min(day.Day, DateTime.DaysInMonth(year, day.Month)));

    public static DateOnly NextOccurrence(PersonalDay day, DateOnly from)
    {
        int year = YearOf(day, from);
        if (day.Year is { } start && start > year) year = start;
        var date = DateInYear(day, year);
        return date >= from ? date : DateInYear(day, year + 1);
    }

    public static bool OccursOn(PersonalDay day, DateOnly date)
    {
        int year = YearOf(day, date);
        return (day.Year is not { } start || year >= start) && DateInYear(day, year) == date;
    }

    /// <summary>Ví dụ "giỗ lần thứ 5", "tròn 30 tuổi"; rỗng khi không có năm gốc.</summary>
    public static string CountText(PersonalDay day, DateOnly occurrence)
    {
        if (day.Year is not { } start) return "";
        int count = YearOf(day, occurrence) - start;
        if (count <= 0) return "";
        return day.Kind switch
        {
            PersonalDayKind.Memorial => count == 1 ? "giỗ đầu" : $"giỗ lần thứ {count}",
            PersonalDayKind.Birthday => $"tròn {count} tuổi",
            _ => $"{count} năm"
        };
    }

    private static int YearOf(PersonalDay day, DateOnly date)
        => day.IsLunar ? LunarMath.FromSolar(date).Year : date.Year;
}
