using System.Windows.Media;

namespace MiniDashboard.Helpers;

public static class ColorMath
{
    public static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static bool SameHex(string a, string b) =>
        string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Độ sáng tương đối theo WCAG, 0..1.</summary>
    public static double Luminance(Color c)
    {
        static double Lin(byte v)
        {
            double s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    /// <summary>true nếu nền này nên dùng chữ tối để đọc rõ hơn.</summary>
    public static bool PrefersDarkText(Color bg) => Luminance(bg) > 0.179;

    /// <summary>Trộn a → b theo t (0 = a, 1 = b), bỏ qua alpha.</summary>
    public static Color Mix(Color a, Color b, double t)
    {
        byte M(byte x, byte y) => (byte)Math.Round(x + (y - x) * t);
        return Color.FromRgb(M(a.R, b.R), M(a.G, b.G), M(a.B, b.B));
    }

    public static Color WithAlpha(Color c, byte alpha) => Color.FromArgb(alpha, c.R, c.G, c.B);
}
