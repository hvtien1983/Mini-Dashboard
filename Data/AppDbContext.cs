using Microsoft.EntityFrameworkCore;
using MiniDashboard.Models;

namespace MiniDashboard.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<DashboardPage> Pages => Set<DashboardPage>();
    public DbSet<WidgetInstance> WidgetInstances => Set<WidgetInstance>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<PersonalDay> PersonalDays => Set<PersonalDay>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<DashboardPage>(e =>
        {
            e.ToTable("Pages");
            e.HasQueryFilter(x => x.DeletedAtUtc == null);
            e.Property(x => x.Title).HasMaxLength(100).IsRequired();
            e.HasMany(x => x.Widgets)
                .WithOne(x => x.Page)
                .HasForeignKey(x => x.PageId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<WidgetInstance>(e =>
        {
            e.ToTable("WidgetInstances");
            e.HasQueryFilter(x => x.DeletedAtUtc == null);
            e.HasIndex(x => new { x.PageId, x.SortOrder });
            e.Property(x => x.WidgetKey).HasMaxLength(64).IsRequired();
            e.Property(x => x.SettingsJson).IsRequired();
        });

        b.Entity<PersonalDay>(e =>
        {
            e.ToTable("PersonalDays");
            e.HasQueryFilter(x => x.DeletedAtUtc == null);
            e.Property(x => x.Title).HasMaxLength(PersonalDay.MaxTitleLength).IsRequired();
        });

        b.Entity<AppSetting>(e =>
        {
            e.ToTable("AppSettings");
            e.HasKey(x => x.Key);
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Touch();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        Touch();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void Touch()
    {
        foreach (var entry in ChangeTracker.Entries<EntityBase>()
                     .Where(x => x.State == EntityState.Modified))
        {
            entry.Entity.UpdatedAtUtc = DateTime.UtcNow;
        }
    }
}
