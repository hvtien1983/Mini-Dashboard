using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using MiniDashboard.Data;
using MiniDashboard.Helpers;
using MiniDashboard.Models;

namespace MiniDashboard.Services;

public readonly record struct ThemeSettings(string BgHex, int OpacityPercent);

public interface IThemeService
{
    ThemeSettings Saved { get; }
    void Load();                                    // đọc DB rồi áp dụng
    void Apply(string bgHex, int opacityPercent);   // xem trước, KHÔNG lưu
    void Save(string bgHex, int opacityPercent);    // lưu DB + áp dụng + cập nhật Saved
}

public sealed class ThemeService : IThemeService
{
    private const string KeyBg = "ui.bg.color";
    private const string KeyOpacity = "ui.bg.opacity";

    private readonly IDbContextFactory<AppDbContext> _factory;

    public ThemeService(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public ThemeSettings Saved { get; private set; } =
        new(ThemePresets.DefaultHex, ThemePresets.DefaultOpacity);

    public void Load()
    {
        using var db = _factory.CreateDbContext();
        string? bg = db.AppSettings.FirstOrDefault(s => s.Key == KeyBg)?.Value;
        string? op = db.AppSettings.FirstOrDefault(s => s.Key == KeyOpacity)?.Value;

        string hex = IsValidHex(bg) ? bg! : ThemePresets.DefaultHex;
        int opacity = int.TryParse(op, out var o) ? ClampOpacity(o) : ThemePresets.DefaultOpacity;

        Saved = new ThemeSettings(hex, opacity);
        Apply(hex, opacity);
    }

    public void Save(string bgHex, int opacityPercent)
    {
        opacityPercent = ClampOpacity(opacityPercent);

        using (var db = _factory.CreateDbContext())
        {
            Upsert(db, KeyBg, bgHex);
            Upsert(db, KeyOpacity, opacityPercent.ToString());
            db.SaveChanges();
        }

        Saved = new ThemeSettings(bgHex, opacityPercent);
        Apply(bgHex, opacityPercent);
    }

    public void Apply(string bgHex, int opacityPercent)
    {
        opacityPercent = ClampOpacity(opacityPercent);
        var bg = ColorMath.Parse(bgHex);
        bool darkText = ColorMath.PrefersDarkText(bg);

        Color surface, border;
        if (ColorMath.SameHex(bgHex, ThemePresets.DefaultHex))
        {
            // giữ nguyên giao diện gốc
            surface = ColorMath.Parse(ThemePresets.DefaultSurfaceHex);
            border = ColorMath.Parse(ThemePresets.DefaultBorderHex);
        }
        else
        {
            var toward = darkText ? Colors.Black : Colors.White;
            surface = ColorMath.Mix(bg, toward, 0.08);
            border = ColorMath.Mix(bg, toward, 0.18);
        }

        byte alpha = (byte)Math.Round(255 * opacityPercent / 100.0);
        var res = Application.Current.Resources;

        res["BgBrush"] = Solid(ColorMath.WithAlpha(bg, alpha));          // nền cửa sổ (trong suốt)
        res["SurfaceBrush"] = Solid(ColorMath.WithAlpha(surface, alpha)); // khối widget (trong suốt)
        res["HeaderBrush"] = Solid(surface);                              // TitleBar (đặc)
        res["SolidBgBrush"] = Solid(bg);                                  // cửa sổ phụ như Cài đặt (đặc)
        res["BorderBrush"] = Solid(border);
        res["TextBrush"] = Solid(darkText ? Color.FromRgb(0x1F, 0x29, 0x37) : Color.FromRgb(0xE0, 0xE0, 0xE0));
        res["MutedBrush"] = Solid(darkText ? Color.FromRgb(0x6B, 0x72, 0x80) : Color.FromRgb(0x90, 0x90, 0xA0));
    }

    private static void Upsert(AppDbContext db, string key, string value)
    {
        var row = db.AppSettings.FirstOrDefault(s => s.Key == key);
        if (row == null)
            db.AppSettings.Add(new AppSetting { Key = key, Value = value });
        else
        {
            row.Value = value;
            row.UpdatedAtUtc = DateTime.UtcNow;
        }
    }

    private static SolidColorBrush Solid(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private static int ClampOpacity(int v) =>
        Math.Clamp(v, ThemePresets.MinOpacity, ThemePresets.MaxOpacity);

    private static bool IsValidHex(string? s) =>
        s != null && Regex.IsMatch(s, "^#[0-9A-Fa-f]{6}$");
}
