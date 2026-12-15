using Microsoft.EntityFrameworkCore;
using MiniDashboard.Data;
using MiniDashboard.Models;

namespace MiniDashboard.Services;

public interface IAppSettingsStore
{
    string? Get(string key);
    void Set(string key, string value);
}

public sealed class AppSettingsStore : IAppSettingsStore
{
    private readonly IDbContextFactory<AppDbContext> _factory;

    public AppSettingsStore(IDbContextFactory<AppDbContext> factory) => _factory = factory;

    public string? Get(string key)
    {
        using var db = _factory.CreateDbContext();
        return db.AppSettings.AsNoTracking().FirstOrDefault(s => s.Key == key)?.Value;
    }

    public void Set(string key, string value)
    {
        using var db = _factory.CreateDbContext();
        var row = db.AppSettings.FirstOrDefault(s => s.Key == key);
        if (row == null)
            db.AppSettings.Add(new AppSetting { Key = key, Value = value });
        else
        {
            row.Value = value;
            row.UpdatedAtUtc = DateTime.UtcNow;
        }
        db.SaveChanges();
    }
}
