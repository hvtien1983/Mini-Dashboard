namespace MiniDashboard.Widgets.LunarCalendar;

public sealed record Holiday(string Name, bool IsDayOff = false, bool HideFromUpcoming = false);

/// <summary>Ngày lễ, ngày kỷ niệm của Việt Nam theo dương lịch và âm lịch.</summary>
public static class VietHolidays
{
    // SinceYear: năm đầu tiên có ngày này, để không hiện ở các năm trước đó
    private sealed record Entry(int Day, int Month, string Name, bool IsDayOff = false, int SinceYear = 0, bool HideFromUpcoming = false);

    private static readonly Entry[] Solar =
    [
        new(1, 1, "Tết Dương lịch", true),
        new(9, 1, "Ngày Học sinh, Sinh viên Việt Nam", SinceYear: 1950),
        new(3, 2, "Thành lập Đảng Cộng sản Việt Nam", SinceYear: 1930),
        new(14, 2, "Lễ Tình nhân"),
        new(27, 2, "Ngày Thầy thuốc Việt Nam", SinceYear: 1955),
        new(8, 3, "Quốc tế Phụ nữ", SinceYear: 1911),
        new(26, 3, "Thành lập Đoàn TNCS Hồ Chí Minh", SinceYear: 1931),
        new(21, 4, "Ngày Sách và Văn hóa đọc Việt Nam", SinceYear: 2014),
        new(30, 4, "Giải phóng miền Nam, thống nhất đất nước", true, 1975),
        new(1, 5, "Quốc tế Lao động", true),
        new(7, 5, "Chiến thắng Điện Biên Phủ", SinceYear: 1954),
        new(19, 5, "Ngày sinh Chủ tịch Hồ Chí Minh"),
        new(1, 6, "Quốc tế Thiếu nhi", SinceYear: 1950),
        new(21, 6, "Ngày Báo chí Cách mạng Việt Nam", SinceYear: 1925),
        new(28, 6, "Ngày Gia đình Việt Nam", SinceYear: 2001),
        new(27, 7, "Ngày Thương binh, Liệt sĩ", SinceYear: 1947),
        new(19, 8, "Cách mạng Tháng Tám", SinceYear: 1945),
        new(2, 9, "Quốc khánh", true, 1945),
        new(10, 10, "Giải phóng Thủ đô", SinceYear: 1954),
        new(13, 10, "Ngày Doanh nhân Việt Nam", SinceYear: 2004),
        new(20, 10, "Ngày Phụ nữ Việt Nam", SinceYear: 1930),
        new(20, 11, "Ngày Nhà giáo Việt Nam", SinceYear: 1982),
        new(24, 11, "Ngày Văn hóa Việt Nam", true, 2026),
        new(22, 12, "Thành lập Quân đội nhân dân Việt Nam", SinceYear: 1944),
        new(24, 12, "Đêm Giáng sinh"),
        new(25, 12, "Lễ Giáng sinh")
    ];

    private static readonly Entry[] Lunar =
    [
        new(1, 1, "Tết Nguyên đán (mùng 1)", true),
        new(2, 1, "Tết Nguyên đán (mùng 2)", true, HideFromUpcoming: true),
        new(3, 1, "Tết Nguyên đán (mùng 3)", true, HideFromUpcoming: true),
        new(15, 1, "Tết Nguyên tiêu (rằm tháng Giêng)"),
        new(3, 3, "Tết Hàn thực"),
        new(10, 3, "Giỗ Tổ Hùng Vương", true),
        new(15, 4, "Lễ Phật đản"),
        new(5, 5, "Tết Đoan ngọ"),
        new(7, 7, "Thất tịch"),
        new(15, 7, "Lễ Vu lan (rằm tháng Bảy)"),
        new(15, 8, "Tết Trung thu"),
        new(9, 9, "Tết Trùng cửu"),
        new(15, 10, "Tết Hạ nguyên"),
        new(23, 12, "Tiễn ông Công, ông Táo")
    ];

    /// <param name="startingTerm">Tên tiết khí bắt đầu đúng ngày này, null nếu không có.</param>
    public static IReadOnlyList<Holiday> On(DateOnly date, LunarDate lunar, string? startingTerm)
    {
        var result = new List<Holiday>();
        if (!lunar.IsLeap)
        {
            foreach (var e in Lunar)
                if (e.Day == lunar.Day && e.Month == lunar.Month)
                    result.Add(new Holiday(e.Name, e.IsDayOff, e.HideFromUpcoming));
            if (lunar.Month == 12 && lunar.Day == lunar.MonthLength) result.Add(new Holiday("Giao thừa", true));
        }
        if (startingTerm == "Thanh minh") result.Add(new Holiday("Tết Thanh minh"));
        foreach (var e in Solar)
            if (e.Day == date.Day && e.Month == date.Month && date.Year >= e.SinceYear)
                result.Add(new Holiday(e.Name, e.IsDayOff));
        return result;
    }
}
