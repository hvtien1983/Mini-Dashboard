using Microsoft.EntityFrameworkCore;
using MiniDashboard.Helpers;
using MiniDashboard.Models;

namespace MiniDashboard.Data;

public static class DbInitializer
{
    public static void Initialize(IDbContextFactory<AppDbContext> factory)
    {
        AppPaths.EnsureDirectories();
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
        SeedPages(db);
        SeedDefaultWidgets(db);
    }

    private const string SeedFlag = "seed.widgets.v1";

    private static void SeedDefaultWidgets(AppDbContext db)
    {
        if (db.AppSettings.Any(s => s.Key == SeedFlag)) return;

        var info = db.Pages.FirstOrDefault(p => p.Title == "Info");
        if (info != null)
        {
            db.WidgetInstances.Add(new WidgetInstance
            {
                PageId = info.Id,
                WidgetKey = "clock",
                SortOrder = 0,
                Size = WidgetSize.Compact,
                SettingsJson = "{}"
            });
        }

        db.AppSettings.Add(new AppSetting { Key = SeedFlag, Value = "done" });
        db.SaveChanges();
    }

    private static void SeedPages(AppDbContext db)
    {
        if (db.Pages.IgnoreQueryFilters().Any()) return;

        db.Pages.AddRange(
            new DashboardPage { Title = "Info", Icon = "🕒", SortOrder = 0 },
            new DashboardPage { Title = "Tasks", Icon = "✅", SortOrder = 1 },
            new DashboardPage { Title = "Companion", Icon = "🐾", SortOrder = 2 },
            new DashboardPage { Title = "Relax", Icon = "🎧", SortOrder = 3 });
        db.SaveChanges();
    }
}