namespace MiniDashboard.Widgets.LunarCalendar;

/// <summary>Ngày âm lịch Việt Nam. MonthLength là số ngày của tháng âm đó (29 hoặc 30).</summary>
public readonly record struct LunarDate(int Day, int Month, int Year, bool IsLeap, int MonthLength);

/// <summary>
/// Đổi dương lịch sang âm lịch và ngược lại, tính theo giờ Việt Nam (UTC+7) bằng thuật toán của Hồ Ngọc Đức.
/// Không dùng ChineseLunisolarCalendar của .NET: lớp đó tính theo UTC+8 nên có năm lệch với lịch Việt Nam.
/// </summary>
public static class LunarMath
{
    private const double TimeZone = 7;
    private const double NewMoonEpoch = 2415021.076998695;
    private const double SynodicMonth = 29.530588853;

    /// <summary>Khoảng ngày widget cho phép xem.</summary>
    public static readonly DateOnly MinDate = new(1900, 2, 1);
    public static readonly DateOnly MaxDate = new(2100, 12, 31);

    /// <summary>Số ngày Julius (tính ở giữa trưa).</summary>
    public static int ToJulianDay(DateOnly date) => date.DayNumber + 1721426;

    public static DateOnly FromJulianDay(int jd) => DateOnly.FromDayNumber(jd - 1721426);

    public static LunarDate FromSolar(DateOnly date)
    {
        int jd = ToJulianDay(date);
        // Độ dài tháng thật dao động quanh giá trị trung bình nên k ước lượng có thể lệch một tháng
        int k = (int)Math.Floor((jd - NewMoonEpoch) / SynodicMonth) + 1;
        while (NewMoonDay(k) > jd) k--;
        int monthStart = NewMoonDay(k);
        int monthLength = NewMoonDay(k + 1) - monthStart;

        int a11 = Month11Start(date.Year);
        int b11;
        int lunarYear;
        if (a11 >= monthStart)
        {
            lunarYear = date.Year;
            b11 = a11;
            a11 = Month11Start(date.Year - 1);
        }
        else
        {
            lunarYear = date.Year + 1;
            b11 = Month11Start(date.Year + 1);
        }

        int diff = (monthStart - a11) / 29;
        int month = diff + 11;
        bool isLeap = false;
        if (b11 - a11 > 365)
        {
            int leapOffset = LeapMonthOffset(a11);
            if (diff >= leapOffset)
            {
                month = diff + 10;
                isLeap = diff == leapOffset;
            }
        }
        if (month > 12) month -= 12;
        if (month >= 11 && diff < 4) lunarYear--;
        return new LunarDate(jd - monthStart + 1, month, lunarYear, isLeap, monthLength);
    }

    /// <summary>
    /// Đổi ngày của tháng thường (không nhuận) sang dương lịch.
    /// Ngày 30 của tháng chỉ có 29 ngày được tính vào ngày cuối tháng.
    /// </summary>
    public static DateOnly ToSolar(int day, int month, int year)
    {
        int a11 = Month11Start(month < 11 ? year - 1 : year);
        int b11 = Month11Start(month < 11 ? year : year + 1);
        int offset = month < 11 ? month + 1 : month - 11;
        if (b11 - a11 > 365 && offset >= LeapMonthOffset(a11)) offset++;

        int k = (int)Math.Floor(0.5 + (a11 - NewMoonEpoch) / SynodicMonth);
        int start = NewMoonDay(k + offset);
        int length = NewMoonDay(k + offset + 1) - start;
        return FromJulianDay(start + Math.Clamp(day, 1, length) - 1);
    }

    /// <summary>Kinh độ mặt trời (độ, 0 đến 360) lúc 0 giờ Việt Nam của ngày Julius đã cho.</summary>
    public static double SunLongitudeAtMidnight(int jd)
    {
        double t = (jd - 0.5 - TimeZone / 24 - 2451545.0) / 36525;
        double t2 = t * t;
        const double rad = Math.PI / 180;
        double m = 357.52910 + 35999.05030 * t - 0.0001559 * t2 - 0.00000048 * t * t2;
        double l0 = 280.46645 + 36000.76983 * t + 0.0003032 * t2;
        double dl = (1.914600 - 0.004817 * t - 0.000014 * t2) * Math.Sin(rad * m)
                    + (0.019993 - 0.000101 * t) * Math.Sin(rad * 2 * m)
                    + 0.000290 * Math.Sin(rad * 3 * m);
        // Chương động và quang sai: đưa về kinh độ biểu kiến
        double omega = 125.04 - 1934.136 * t;
        double l = l0 + dl - 0.00569 - 0.00478 * Math.Sin(rad * omega);
        return l - 360 * Math.Floor(l / 360);
    }

    // Ngày Julius chứa điểm Sóc thứ k kể từ 1/1/1900
    private static int NewMoonDay(int k)
    {
        double t = k / 1236.85;
        double t2 = t * t;
        double t3 = t2 * t;
        const double dr = Math.PI / 180;
        double jd1 = 2415020.75933 + 29.53058868 * k + 0.0001178 * t2 - 0.000000155 * t3
                     + 0.00033 * Math.Sin((166.56 + 132.87 * t - 0.009173 * t2) * dr);
        double m = 359.2242 + 29.10535608 * k - 0.0000333 * t2 - 0.00000347 * t3;
        double mpr = 306.0253 + 385.81691806 * k + 0.0107306 * t2 + 0.00001236 * t3;
        double f = 21.2964 + 390.67050646 * k - 0.0016528 * t2 - 0.00000239 * t3;
        double c1 = (0.1734 - 0.000393 * t) * Math.Sin(m * dr) + 0.0021 * Math.Sin(2 * dr * m)
                    - 0.4068 * Math.Sin(mpr * dr) + 0.0161 * Math.Sin(dr * 2 * mpr)
                    - 0.0004 * Math.Sin(dr * 3 * mpr)
                    + 0.0104 * Math.Sin(dr * 2 * f) - 0.0051 * Math.Sin(dr * (m + mpr))
                    - 0.0074 * Math.Sin(dr * (m - mpr)) + 0.0004 * Math.Sin(dr * (2 * f + m))
                    - 0.0004 * Math.Sin(dr * (2 * f - m)) - 0.0006 * Math.Sin(dr * (2 * f + mpr))
                    + 0.0010 * Math.Sin(dr * (2 * f - mpr)) + 0.0005 * Math.Sin(dr * (2 * mpr + m));
        double deltaT = t < -11
            ? 0.001 + 0.000839 * t + 0.0002261 * t2 - 0.00000845 * t3 - 0.000000081 * t * t3
            : -0.000278 + 0.000265 * t + 0.000262 * t2;
        return (int)Math.Floor(jd1 + c1 - deltaT + 0.5 + TimeZone / 24);
    }

    // Trung khí của tháng: 0 đến 11, mỗi cung 30 độ
    private static int SunSector(int jd) => (int)(SunLongitudeAtMidnight(jd) / 30);

    // Ngày đầu tháng 11 âm, tháng chứa Đông chí
    private static int Month11Start(int year)
    {
        int off = ToJulianDay(new DateOnly(year, 12, 31)) - 2415021;
        int k = (int)Math.Floor(off / SynodicMonth);
        int start = NewMoonDay(k);
        return SunSector(start) >= 9 ? NewMoonDay(k - 1) : start;
    }

    // Tháng nhuận là tháng đầu tiên không chứa trung khí sau tháng 11
    private static int LeapMonthOffset(int a11)
    {
        int k = (int)Math.Floor((a11 - NewMoonEpoch) / SynodicMonth + 0.5);
        int i = 1;
        int arc = SunSector(NewMoonDay(k + i));
        int last;
        do
        {
            last = arc;
            i++;
            arc = SunSector(NewMoonDay(k + i));
        } while (arc != last && i < 14);
        return i - 1;
    }
}
