using Microsoft.EntityFrameworkCore;
using MiniDashboard.Data;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.LunarCalendar;

public interface IPersonalDayStore
{
    IReadOnlyList<PersonalDay> GetAll();
    void Save(PersonalDay day);
    void Delete(Guid id);
}

/// <summary>Lưu trong bảng riêng, không trong settings của thẻ: gỡ widget rồi thêm lại vẫn còn dữ liệu.</summary>
public sealed class PersonalDayStore(IDbContextFactory<AppDbContext> factory) : IPersonalDayStore
{
    public IReadOnlyList<PersonalDay> GetAll()
    {
        using var db = factory.CreateDbContext();
        return db.PersonalDays.AsNoTracking().ToList();
    }

    public void Save(PersonalDay day)
    {
        using var db = factory.CreateDbContext();
        var row = db.PersonalDays.FirstOrDefault(d => d.Id == day.Id);
        if (row is null)
        {
            db.PersonalDays.Add(day);
        }
        else
        {
            row.Title = day.Title;
            row.Kind = day.Kind;
            row.IsLunar = day.IsLunar;
            row.Day = day.Day;
            row.Month = day.Month;
            row.Year = day.Year;
            row.Note = day.Note;
        }
        db.SaveChanges();
    }

    public void Delete(Guid id)
    {
        using var db = factory.CreateDbContext();
        var row = db.PersonalDays.FirstOrDefault(d => d.Id == id);
        if (row is null) return;
        row.DeletedAtUtc = DateTime.UtcNow;
        db.SaveChanges();
    }
}
