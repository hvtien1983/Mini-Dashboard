namespace MiniDashboard.Services;

public sealed record ColorPreset(string Name, string Hex);

public static class ThemePresets
{
    public const string DefaultHex = "#1E1E2E";
    public const string DefaultSurfaceHex = "#2A2A3C";
    public const string DefaultBorderHex = "#3A3A4C";
    public const int DefaultOpacity = 100;
    public const int MinOpacity = 20;
    public const int MaxOpacity = 100;

    public static IReadOnlyList<ColorPreset> All { get; } = new List<ColorPreset>
    {
        new("Trắng tinh", "#FFFFFF"),
        new("Trắng ngà / Kem nhạt", "#FAF8F5"),
        new("Xám siêu nhạt", "#F4F5F7"),
        new("Xám bạc", "#E5E7EB"),
        new("Xám trung tính", "#9CA3AF"),
        new("Xám than đậm", "#1F2937"),
        new("Đen nhám", "#111827"),
        new("Xanh navy đậm", "#0F172A"),
        new("Xanh dương cổ điển", "#2563EB"),
        new("Xanh da trời nhạt", "#E0F2FE"),
        new("Xanh ngọc / Teal", "#0D9488"),
        new("Xanh bạc hà nhạt", "#CCFBF1"),
        new("Xanh lá cây", "#16A34A"),
        new("Xanh lá pastel", "#DCFCE7"),
        new("Vàng chanh / Vàng tươi", "#FACC15"),
        new("Vàng kem", "#FEF9C3"),
        new("Cam tươi", "#F97316"),
        new("Cam đào nhạt", "#FFEDD5"),
        new("Đỏ tươi", "#DC2626"),
        new("Đỏ hồng / San hô", "#F43F5E"),
        new("Hồng pastel", "#FCE7F3"),
        new("Tím oải hương nhạt", "#F3E8FF"),
        new("Tím đậm", "#7C3AED"),
        new("Nâu mocha / Be đất", "#D6C7B2"),
    };
}
