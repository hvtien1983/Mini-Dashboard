using System.Globalization;

namespace MiniDashboard.Widgets.LunarCalendar;

/// <summary>Một giờ hoàng đạo: tên chi và khoảng giờ đồng hồ.</summary>
public sealed record LuckyHour(string Name, string Range);

/// <summary>Mọi thông tin lịch của một ngày: âm lịch, can chi, hoàng đạo, trực, tiết khí, ngày lễ.</summary>
public sealed class AlmanacDay
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    private static readonly string[] Can = ["Giáp", "Ất", "Bính", "Đinh", "Mậu", "Kỷ", "Canh", "Tân", "Nhâm", "Quý"];
    private static readonly string[] Chi = ["Tý", "Sửu", "Dần", "Mão", "Thìn", "Tỵ", "Ngọ", "Mùi", "Thân", "Dậu", "Tuất", "Hợi"];

    private static readonly string[] MonthNames =
        ["Giêng", "Hai", "Ba", "Tư", "Năm", "Sáu", "Bảy", "Tám", "Chín", "Mười", "Mười Một", "Chạp"];

    // 12 sao theo thứ tự đi từ Thanh Long
    private static readonly (string Name, bool IsGood)[] Stars =
    [
        ("Thanh Long", true), ("Minh Đường", true), ("Thiên Hình", false), ("Chu Tước", false),
        ("Kim Quỹ", true), ("Bảo Quang", true), ("Bạch Hổ", false), ("Ngọc Đường", true),
        ("Thiên Lao", false), ("Nguyên Vũ", false), ("Tư Mệnh", true), ("Câu Trận", false)
    ];

    private static readonly string[] Officers =
        ["Kiến", "Trừ", "Mãn", "Bình", "Định", "Chấp", "Phá", "Nguy", "Thành", "Thu", "Khai", "Bế"];

    // Bắt đầu từ kinh độ mặt trời 0 độ, mỗi tiết 15 độ
    private static readonly string[] SolarTerms =
    [
        "Xuân phân", "Thanh minh", "Cốc vũ", "Lập hạ", "Tiểu mãn", "Mang chủng", "Hạ chí", "Tiểu thử",
        "Đại thử", "Lập thu", "Xử thử", "Bạch lộ", "Thu phân", "Hàn lộ", "Sương giáng", "Lập đông",
        "Tiểu tuyết", "Đại tuyết", "Đông chí", "Tiểu hàn", "Đại hàn", "Lập xuân", "Vũ thủy", "Kinh trập"
    ];

    // Nạp âm theo từng cặp ngày của vòng 60, từ Giáp Tý
    private static readonly string[] NapAm =
    [
        "Hải Trung Kim", "Lư Trung Hỏa", "Đại Lâm Mộc", "Lộ Bàng Thổ", "Kiếm Phong Kim", "Sơn Đầu Hỏa",
        "Giản Hạ Thủy", "Thành Đầu Thổ", "Bạch Lạp Kim", "Dương Liễu Mộc", "Tuyền Trung Thủy", "Ốc Thượng Thổ",
        "Tích Lịch Hỏa", "Tùng Bách Mộc", "Trường Lưu Thủy", "Sa Trung Kim", "Sơn Hạ Hỏa", "Bình Địa Mộc",
        "Bích Thượng Thổ", "Kim Bạch Kim", "Phú Đăng Hỏa", "Thiên Hà Thủy", "Đại Trạch Thổ", "Thoa Xuyến Kim",
        "Tang Đố Mộc", "Đại Khê Thủy", "Sa Trung Thổ", "Thiên Thượng Hỏa", "Thạch Lựu Mộc", "Đại Hải Thủy"
    ];

    public AlmanacDay(DateOnly date)
    {
        Date = date;
        Lunar = LunarMath.FromSolar(date);
        int jd = LunarMath.ToJulianDay(date);

        int dayCan = (jd + 9) % 10;
        int dayChi = (jd + 1) % 12;
        DayName = $"{Can[dayCan]} {Chi[dayChi]}";
        MonthName = $"{Can[(Lunar.Year * 12 + Lunar.Month + 3) % 10]} {Chi[(Lunar.Month + 1) % 12]}";
        YearName = YearCanChi(Lunar.Year);
        ClashText = $"Tuổi {Chi[(dayChi + 6) % 12]}";
        int cycle = Enumerable.Range(0, 60).First(i => i % 10 == dayCan && i % 12 == dayChi);
        NapAmText = NapAm[cycle / 2];

        // Tiết khí và trực tính theo cuối ngày: ngày giao tiết đã thuộc tiết mới
        double longitude = LunarMath.SunLongitudeAtMidnight(jd + 1);
        int term = (int)(longitude / 15);
        SolarTerm = SolarTerms[term];
        IsSolarTermStart = term != (int)(LunarMath.SunLongitudeAtMidnight(jd) / 15);
        int solarMonthChi = ((int)((longitude + 45) / 30) + 2) % 12;
        Officer = Officers[(dayChi - solarMonthChi + 12) % 12];

        Holidays = VietHolidays.On(date, Lunar, IsSolarTermStart ? SolarTerm : null);
    }

    public DateOnly Date { get; }
    public LunarDate Lunar { get; }

    public string DayName { get; }
    public string MonthName { get; }
    public string YearName { get; }
    public string NapAmText { get; }
    public string ClashText { get; }
    public string Officer { get; }
    public string SolarTerm { get; }
    public bool IsSolarTermStart { get; }
    public IReadOnlyList<Holiday> Holidays { get; }

    // Hoàng đạo đang ẩn theo ý người dùng.
    private int DayChi => (LunarMath.ToJulianDay(Date) + 1) % 12;
    // Tháng Dần, Thân: Thanh Long ở Tý; mỗi tháng sau lùi thêm hai chi.
    private (string Name, bool IsGood) Star => Stars[(DayChi - DragonStart((Lunar.Month + 1) % 12) + 12) % 12];
    public bool IsLuckyDay => Star.IsGood;
    public string StarName => Star.Name;
    private IReadOnlyList<LuckyHour>? _luckyHours;
    public IReadOnlyList<LuckyHour> LuckyHours => _luckyHours ??= BuildLuckyHours();

    private IReadOnlyList<LuckyHour> BuildLuckyHours()
    {
        int start = DragonStart(DayChi);
        return [.. Enumerable.Range(0, 12)
            .Where(h => Stars[(h - start + 12) % 12].IsGood)
            .Select(h => new LuckyHour(Chi[h], $"{(h * 2 + 23) % 24}-{h * 2 + 1}h"))];
    }

    public bool IsHoliday => Holidays.Count > 0;
    public bool IsDayOff => Holidays.Any(h => h.IsDayOff);
    public bool IsRedDay => Date.DayOfWeek == DayOfWeek.Sunday || IsDayOff;

    public string SolarDayText => Date.Day.ToString(CultureInfo.InvariantCulture);
    public string SolarMonthText => $"THÁNG {Date.Month} · {Date.Year}";
    public string WeekdayText => Weekday(Date);
    public string FullDateText => $"{WeekdayText}, {Date:dd/MM/yyyy}";

    public string LunarDayText => Lunar.Day.ToString(CultureInfo.InvariantCulture);
    public string LunarMonthText => $"Tháng {MonthNames[Lunar.Month - 1]}{(Lunar.IsLeap ? " nhuận" : "")} {(Lunar.MonthLength == 30 ? "(đủ)" : "(thiếu)")}";
    public string LunarYearText => $"Năm {YearName}";
    public string LunarDateText => $"{Lunar.Day}/{Lunar.Month}{(Lunar.IsLeap ? " nhuận" : "")} năm {YearName}";

    public string StarText => $"{StarName} {(IsLuckyDay ? "hoàng đạo" : "hắc đạo")}";
    public string SolarTermText => IsSolarTermStart ? $"{SolarTerm} (bắt đầu)" : SolarTerm;
    // Dấu cách không ngắt giữ tên giờ và khoảng giờ trên cùng một dòng
    public string LuckyHoursText => string.Join(", ", LuckyHours.Select(h => $"{h.Name}\u00A0({h.Range})"));
    public string HolidaysText => string.Join("\n", Holidays.Select(h => h.Name));

    /// <summary>Ngày dân gian kiêng việc lớn; rỗng nếu không phải.</summary>
    public string TabooText
    {
        get
        {
            var names = new List<string>();
            if (Lunar.Day is 5 or 14 or 23) names.Add("Nguyệt kỵ");
            if (Lunar.Day is 3 or 7 or 13 or 18 or 22 or 27) names.Add("Tam nương");
            return string.Join(", ", names);
        }
    }

    public bool HasTaboo => TabooText.Length > 0;

    public static string YearCanChi(int lunarYear) => $"{Can[(lunarYear + 6) % 10]} {Chi[(lunarYear + 8) % 12]}";

    public static string Weekday(DateOnly date)
    {
        var text = date.ToString("dddd", Vi);
        return char.ToUpper(text[0], Vi) + text[1..];
    }

    // Vị trí Thanh Long theo chi của tháng (hoặc của ngày, khi tính giờ)
    private static int DragonStart(int chi) => (chi + 10) % 6 * 2;
}
