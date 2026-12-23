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
    void Load();
    void Apply(string bgHex, int opacityPercent);
    void Save(string bgHex, int opacityPercent);
}

public sealed class ThemeService : IThemeService
{
    private const string KeyTheme = "ui.theme";
    private const string KeyOpacity = "ui.opacity";

    private readonly IDbContextFactory<AppDbContext> _factory;

    public ThemeService(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public ThemeSettings Saved { get; private set; } =
        new("indigo", ThemePresets.DefaultOpacity);

    public void Load()
    {
        using var db = _factory.CreateDbContext();
        string? themeId = db.AppSettings.FirstOrDefault(s => s.Key == KeyTheme)?.Value;
        string? op = db.AppSettings.FirstOrDefault(s => s.Key == KeyOpacity)?.Value;

        string id = string.IsNullOrWhiteSpace(themeId) ? "indigo" : themeId;
        int opacity = int.TryParse(op, out var o) ? ClampOpacity(o) : ThemePresets.DefaultOpacity;

        Saved = new ThemeSettings(id, opacity);
        ApplyTheme(id, opacity);
    }

    public void Save(string bgHex, int opacityPercent)
    {
        opacityPercent = ClampOpacity(opacityPercent);

        using (var db = _factory.CreateDbContext())
        {
            Upsert(db, KeyTheme, bgHex);
            Upsert(db, KeyOpacity, opacityPercent.ToString());
            db.SaveChanges();
        }

        Saved = new ThemeSettings(bgHex, opacityPercent);
        ApplyTheme(bgHex, opacityPercent);
    }

    public void Apply(string bgHex, int opacityPercent)
    {
        ApplyTheme(bgHex, opacityPercent);
    }

    public void ApplyTheme(string? themeId, int opacityPercent)
    {
        // tạm tắt độ trong suốt
        opacityPercent = 100;
        var preset = FindOrDefault(themeId);

        byte alpha = (byte)Math.Round(opacityPercent / 100.0 * 255);
        var res = Application.Current.Resources;

        SetBrush(res, "BgBrush", ColorMath.Parse(preset.BaseBg), alpha);
        SetBrush(res, "SurfaceBrush", ColorMath.Parse(preset.Surface), alpha);
        SetBrush(res, "HeaderBrush", ColorMath.Parse(preset.Header), 255);
        SetBrush(res, "SolidBgBrush", ColorMath.Parse(preset.SolidBg), 255);

        res["AccentBrush"] = Solid(ColorMath.Parse(preset.Accent));
        res["TextBrush"] = Solid(ColorMath.Parse(preset.Text));
        res["MutedBrush"] = Solid(ColorMath.Parse(preset.Muted));
        res["BorderBrush"] = Solid(ColorMath.Parse(preset.Border));
    }

    private static Models.ThemePreset FindOrDefault(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            foreach (var preset in Models.ThemePresets.All)
            {
                if (string.Equals(preset.Id, id, StringComparison.OrdinalIgnoreCase))
                    return preset;
            }
        }
        return Models.ThemePresets.All[0]; // default "indigo"
    }

    private static void SetBrush(ResourceDictionary res, string key, Color color, byte alpha)
    {
        var targetColor = Color.FromArgb(alpha, color.R, color.G, color.B);
        if (res[key] is SolidColorBrush existing && !existing.IsFrozen)
        {
            existing.Color = targetColor;
        }
        else
        {
            res[key] = Solid(targetColor);
        }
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
}
