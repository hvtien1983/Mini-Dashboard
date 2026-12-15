using System.Globalization;

namespace MiniDashboard.Widgets.Weather;

/// <summary>
/// 34 đơn vị hành chính cấp tỉnh (Nghị quyết 202/2025/QH15): 6 thành phố trực thuộc trung ương và 28 tỉnh.
/// Toạ độ là trung tâm chính trị - hành chính (tỉnh lỵ) theo Nghị quyết 60-NQ/TW. Giá trị gần đúng, đủ cho dự báo thời tiết.
/// </summary>
public static class WeatherCities
{
    private static readonly CityLocation[] Raw =
    {
        // 6 thành phố trực thuộc trung ương
        new CityLocation("Hà Nội", 21.0285, 105.8542),
        new CityLocation("Huế", 16.4637, 107.5909),
        new CityLocation("Hải Phòng", 20.8449, 106.6881),
        new CityLocation("Đà Nẵng", 16.0544, 108.2022),
        new CityLocation("Cần Thơ", 10.0452, 105.7469),
        new CityLocation("TP. Hồ Chí Minh", 10.8231, 106.6297),

        // 11 tỉnh giữ nguyên
        new CityLocation("Cao Bằng", 22.6657, 106.2522),
        new CityLocation("Lạng Sơn", 21.8537, 106.7615),
        new CityLocation("Quảng Ninh", 20.9712, 107.0448),     // Hạ Long
        new CityLocation("Lai Châu", 22.3864, 103.4703),
        new CityLocation("Điện Biên", 21.3860, 103.0230),      // Điện Biên Phủ
        new CityLocation("Sơn La", 21.3256, 103.9188),
        new CityLocation("Thanh Hóa", 19.8067, 105.7852),
        new CityLocation("Nghệ An", 18.6796, 105.6813),        // Vinh
        new CityLocation("Hà Tĩnh", 18.3428, 105.9057),

        // Tỉnh hình thành sau sáp nhập (toạ độ theo tỉnh lỵ mới)
        new CityLocation("Tuyên Quang", 21.8233, 105.2143),
        new CityLocation("Lào Cai", 21.7168, 104.8986),        // tỉnh lỵ đặt tại Yên Bái
        new CityLocation("Thái Nguyên", 21.5928, 105.8442),
        new CityLocation("Phú Thọ", 21.3227, 105.4020),        // Việt Trì
        new CityLocation("Bắc Ninh", 21.2819, 106.1975),       // tỉnh lỵ đặt tại Bắc Giang
        new CityLocation("Hưng Yên", 20.6464, 106.0511),
        new CityLocation("Ninh Bình", 20.2506, 105.9745),
        new CityLocation("Quảng Trị", 17.4689, 106.6223),      // tỉnh lỵ đặt tại Đồng Hới (Quảng Bình)
        new CityLocation("Quảng Ngãi", 15.1205, 108.8040),
        new CityLocation("Gia Lai", 13.7765, 109.2237),        // tỉnh lỵ đặt tại Quy Nhơn (Bình Định)
        new CityLocation("Khánh Hòa", 12.2388, 109.1967),      // Nha Trang
        new CityLocation("Lâm Đồng", 11.9404, 108.4583),       // Đà Lạt
        new CityLocation("Đắk Lắk", 12.6686, 108.0453),        // Buôn Ma Thuột
        new CityLocation("Đồng Nai", 10.9574, 106.8427),       // Biên Hòa
        new CityLocation("Tây Ninh", 10.5359, 106.4134),       // tỉnh lỵ đặt tại Tân An (Long An)
        new CityLocation("Vĩnh Long", 10.2538, 105.9722),
        new CityLocation("Đồng Tháp", 10.3600, 106.3600),      // tỉnh lỵ đặt tại Mỹ Tho (Tiền Giang)
        new CityLocation("Cà Mau", 9.1769, 105.1524),
        new CityLocation("An Giang", 10.0125, 105.0809),       // tỉnh lỵ đặt tại Rạch Giá (Kiên Giang)
    };

    /// <summary>Danh sách đã sắp theo bảng chữ cái tiếng Việt (bỏ tiền tố "TP. " khi sắp xếp).</summary>
    public static IReadOnlyList<CityLocation> All { get; } = Build();

    // Tên cũ (danh sách 10 thành phố trước đây) có thể đã được lưu trong settings của widget.
    private static readonly Dictionary<string, string> LegacyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TP.HCM"] = "TP. Hồ Chí Minh",
        ["Vũng Tàu"] = "TP. Hồ Chí Minh",
        ["Hà Giang"] = "Tuyên Quang",
        ["Nha Trang"] = "Khánh Hòa",
        ["Phú Quốc"] = "An Giang",
        ["Buôn Ma Thuột"] = "Đắk Lắk",
    };

    /// <summary>
    /// Tìm thành phố theo tên đã lưu; nếu không thấy thì thử tên cũ; cuối cùng chọn nơi gần nhất theo toạ độ.
    /// Không bao giờ ném exception.
    /// </summary>
    public static CityLocation Resolve(string? name, double latitude, double longitude)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            var key = name.Trim();

            var exact = All.FirstOrDefault(c => string.Equals(c.Name, key, StringComparison.OrdinalIgnoreCase));
            if (exact is not null) return exact;

            if (LegacyNames.TryGetValue(key, out var mapped))
            {
                var renamed = All.FirstOrDefault(c => c.Name == mapped);
                if (renamed is not null) return renamed;
            }
        }

        return All.OrderBy(c => DistanceSquared(c, latitude, longitude)).First();
    }

    private static IReadOnlyList<CityLocation> Build()
    {
        var vi = StringComparer.Create(CultureInfo.GetCultureInfo("vi-VN"), ignoreCase: true);
        return Raw.OrderBy(c => SortKey(c.Name), vi).ToList();
    }

    private static string SortKey(string name)
        => name.StartsWith("TP. ", StringComparison.Ordinal) ? name[4..] : name;

    private static double DistanceSquared(CityLocation c, double latitude, double longitude)
    {
        double dLat = c.Latitude - latitude;
        double dLon = (c.Longitude - longitude) * Math.Cos(latitude * Math.PI / 180.0);
        return dLat * dLat + dLon * dLon;
    }
}
