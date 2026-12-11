# Giai đoạn 1 — Database, DI, khung widget, thanh tab, widget Clock (Bước 0010–0032)

Kết quả cuối giai đoạn: app có thanh 4 tab đọc từ SQLite, tab Info hiện widget đồng hồ chạy mỗi giây; timer tự dừng khi cửa sổ ẩn.

Điều kiện đầu vào: Giai đoạn 0 đã xong và đã commit; đã cài `dotnet-ef` (xem `KILO_PHASE0.md`, mục Chuẩn bị).

Cách dùng giống giai đoạn 0: mỗi bước một task mới trong Kilo, dán nguyên khối, chờ dòng "đã xong", rồi commit.

---

## Bước 0010 — Thêm NuGet

````
Bước 0010 — Thêm NuGet cho EF Core SQLite và DI

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: MiniDashboard.csproj (qua lệnh dotnet add package)

Việc cần làm: chạy lần lượt ở thư mục chứa MiniDashboard.csproj:
dotnet add package Microsoft.EntityFrameworkCore.Sqlite --version 8.0.11
dotnet add package Microsoft.EntityFrameworkCore.Design --version 8.0.11
dotnet add package Microsoft.Extensions.DependencyInjection --version 8.0.1

Không thêm package nào khác. Sau đó `dotnet build` phải 0 error và in ra các dòng PackageReference hiện có trong csproj.

Xong thì trả lời đúng một dòng: "Bước 0010 đã xong giờ đợi prompt bước 0011".
````

## Bước 0011 — EntityBase và WidgetSize

````
Bước 0011 — EntityBase và WidgetSize

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Models/EntityBase.cs, Models/WidgetSize.cs (tạo mới; tạo thư mục Models nếu chưa có)

Việc cần làm:
1. Tạo Models/EntityBase.cs:

```csharp
namespace MiniDashboard.Models;

public abstract class EntityBase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAtUtc { get; set; }   // xóa mềm
}
```

2. Tạo Models/WidgetSize.cs:

```csharp
namespace MiniDashboard.Models;

public enum WidgetSize
{
    Compact = 0,
    Normal = 1,
    Tall = 2,
    Fill = 3
}
```

Xong thì trả lời đúng một dòng: "Bước 0011 đã xong giờ đợi prompt bước 0012".
````

## Bước 0012 — Entity DashboardPage, WidgetInstance, AppSetting

````
Bước 0012 — Entity DashboardPage, WidgetInstance, AppSetting

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Models/DashboardPage.cs, Models/WidgetInstance.cs, Models/AppSetting.cs (tạo mới)

Lưu ý tên: dùng DashboardPage, KHÔNG đặt tên Page (trùng System.Windows.Controls.Page).

Việc cần làm:
1. Models/DashboardPage.cs:

```csharp
namespace MiniDashboard.Models;

public class DashboardPage : EntityBase
{
    public string Title { get; set; } = "";
    public string Icon { get; set; } = "";
    public int SortOrder { get; set; }
    public List<WidgetInstance> Widgets { get; set; } = new();
}
```

2. Models/WidgetInstance.cs:

```csharp
namespace MiniDashboard.Models;

public class WidgetInstance : EntityBase
{
    public Guid PageId { get; set; }
    public DashboardPage? Page { get; set; }
    public string WidgetKey { get; set; } = "";
    public int SortOrder { get; set; }
    public WidgetSize Size { get; set; } = WidgetSize.Normal;
    public string SettingsJson { get; set; } = "{}";
}
```

3. Models/AppSetting.cs (KHÔNG kế thừa EntityBase):

```csharp
namespace MiniDashboard.Models;

public class AppSetting
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
```

Xong thì trả lời đúng một dòng: "Bước 0012 đã xong giờ đợi prompt bước 0013".
````

## Bước 0013 — AppPaths

````
Bước 0013 — AppPaths

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Helpers/AppPaths.cs (tạo mới)

Việc cần làm: tạo Helpers/AppPaths.cs:

```csharp
using System.IO;

namespace MiniDashboard.Helpers;

public static class AppPaths
{
    public static string DataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MiniDashboard");

    public static string DbPath => Path.Combine(DataDir, "minidashboard.db");

    public static void EnsureDirectories() => Directory.CreateDirectory(DataDir);
}
```

Xong thì trả lời đúng một dòng: "Bước 0013 đã xong giờ đợi prompt bước 0014".
````

## Bước 0014 — AppDbContext

````
Bước 0014 — AppDbContext

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Data/AppDbContext.cs (tạo mới; tạo thư mục Data nếu chưa có)

Việc cần làm: tạo Data/AppDbContext.cs:

```csharp
using Microsoft.EntityFrameworkCore;
using MiniDashboard.Models;

namespace MiniDashboard.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<DashboardPage> Pages => Set<DashboardPage>();
    public DbSet<WidgetInstance> WidgetInstances => Set<WidgetInstance>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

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
```

Xong thì trả lời đúng một dòng: "Bước 0014 đã xong giờ đợi prompt bước 0015".
````

## Bước 0015 — Design-time factory cho EF

````
Bước 0015 — Design-time factory cho EF

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Data/AppDbContextFactory.cs (tạo mới)

Bối cảnh: dự án WPF không có host nên lệnh `dotnet ef` cần factory này để tạo DbContext lúc thiết kế. Factory KHÔNG được trỏ vào DB thật của người dùng.

Việc cần làm: tạo Data/AppDbContextFactory.cs:

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MiniDashboard.Data;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .Options;
        return new AppDbContext(options);
    }
}
```

Xong thì trả lời đúng một dòng: "Bước 0015 đã xong giờ đợi prompt bước 0016".
````

## Bước 0016 — Tạo migration InitialCreate

````
Bước 0016 — Tạo migration InitialCreate

Luật: chỉ làm bước này · không sửa file code nào bằng tay · không git · không `dotnet run` · KHÔNG cài công cụ toàn cục.

Việc cần làm:
1. Chạy ở thư mục chứa MiniDashboard.csproj:
   dotnet ef migrations add InitialCreate --output-dir Data/Migrations
2. Nếu báo không tìm thấy lệnh `dotnet ef`: DỪNG, báo nguyên văn lỗi (người dùng sẽ tự cài). Không tự cài.
3. KHÔNG chạy `dotnet ef database update`.
4. Kiểm tra thư mục Data/Migrations có: file *_InitialCreate.cs, *_InitialCreate.Designer.cs, AppDbContextModelSnapshot.cs.
5. Đọc file *_InitialCreate.cs và xác nhận có tạo 3 bảng: Pages, WidgetInstances, AppSettings.
6. Chạy `dotnet build`, phải 0 error.

Xong thì trả lời đúng một dòng: "Bước 0016 đã xong giờ đợi prompt bước 0017".
````

## Bước 0017 — DbInitializer (migrate, WAL, seed 4 tab)

````
Bước 0017 — DbInitializer

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Data/DbInitializer.cs (tạo mới)

Việc cần làm: tạo Data/DbInitializer.cs:

```csharp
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
```

Chưa gọi DbInitializer ở đâu cả (bước 0022 mới nối).

Xong thì trả lời đúng một dòng: "Bước 0017 đã xong giờ đợi prompt bước 0018".
````

## Bước 0018 — IWidgetDefinition

````
Bước 0018 — IWidgetDefinition

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · KHÔNG tự build ở bước này vì file phụ thuộc WidgetViewModelBase (tạo ở bước 0019); chỉ cần tạo file đúng nội dung.

File được phép đụng: Core/IWidgetDefinition.cs (tạo mới; tạo thư mục Core nếu chưa có)

Việc cần làm: tạo Core/IWidgetDefinition.cs:

```csharp
using MiniDashboard.Models;

namespace MiniDashboard.Core;

public interface IWidgetDefinition
{
    string Key { get; }                  // "clock", "sysmon", "pet", "garden"
    string DisplayName { get; }
    string Icon { get; }
    WidgetSize DefaultSize { get; }
    bool AllowMultiple { get; }
    WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance);
}
```

Xong thì trả lời đúng một dòng: "Bước 0018 đã xong giờ đợi prompt bước 0019".
````

## Bước 0019 — WidgetViewModelBase

````
Bước 0019 — WidgetViewModelBase

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Core/WidgetViewModelBase.cs (tạo mới)

Việc cần làm: tạo Core/WidgetViewModelBase.cs:

```csharp
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Models;

namespace MiniDashboard.Core;

public abstract class WidgetViewModelBase : ObservableObject, IDisposable
{
    protected WidgetViewModelBase(WidgetInstance instance) => Instance = instance;

    public WidgetInstance Instance { get; }

    /// <summary>Host lắng nghe để lưu SettingsJson vào DB (làm ở giai đoạn sau).</summary>
    public event Action<WidgetViewModelBase>? SettingsChanged;

    public virtual void OnShown() { }                 // tab/cửa sổ hiện: bật animation
    public virtual void OnHidden() { }                // tab/cửa sổ ẩn: dừng hẳn
    public virtual void OnTick(DateTime nowUtc) { }   // mỗi 1 giây từ TickService
    public virtual void Dispose() { }

    protected T GetSettings<T>() where T : new()
    {
        try { return JsonSerializer.Deserialize<T>(Instance.SettingsJson) ?? new T(); }
        catch { return new T(); }
    }

    protected void SaveSettings<T>(T value)
    {
        Instance.SettingsJson = JsonSerializer.Serialize(value);
        SettingsChanged?.Invoke(this);
    }
}
```

Xong thì trả lời đúng một dòng: "Bước 0019 đã xong giờ đợi prompt bước 0020".
````

## Bước 0020 — TickService

````
Bước 0020 — TickService

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Services/TickService.cs (tạo mới)

Việc cần làm: tạo Services/TickService.cs gồm interface ITickService và class TickService, theo đặc tả:

```csharp
namespace MiniDashboard.Services;

public interface ITickService
{
    event Action<DateTime>? Tick;       // mỗi 1 giây, tham số là DateTime.UtcNow
    event Action<DateTime>? FastTick;   // ~30 FPS, chỉ chạy khi có người yêu cầu
    bool Paused { get; set; }
    IDisposable RequestFastTick();      // tăng bộ đếm yêu cầu; Dispose() giảm lại
}
```

Cài đặt TickService (sealed, implements ITickService, IDisposable) dùng System.Windows.Threading.DispatcherTimer:
- _slow: Interval 1 giây, mỗi Tick gọi Tick?.Invoke(DateTime.UtcNow). Tự Start() trong constructor.
- _fast: Interval 33 ms, mỗi Tick gọi FastTick?.Invoke(DateTime.UtcNow). Chỉ chạy khi bộ đếm yêu cầu > 0 VÀ không Paused.
- Paused (setter): true thì Stop cả hai timer; false thì Start _slow, và Start _fast nếu bộ đếm > 0.
- RequestFastTick(): tăng bộ đếm; nếu bộ đếm vừa lên 1 và không Paused thì Start _fast; trả về IDisposable mà Dispose() chỉ có tác dụng MỘT lần (gọi lần 2 không làm gì), giảm bộ đếm và Stop _fast khi về 0.
- Dispose(): Stop cả hai timer.

Xong thì trả lời đúng một dòng: "Bước 0020 đã xong giờ đợi prompt bước 0021".
````

## Bước 0021 — WidgetRegistry

````
Bước 0021 — WidgetRegistry

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Services/WidgetRegistry.cs (tạo mới)

Việc cần làm: tạo Services/WidgetRegistry.cs, namespace MiniDashboard.Services, class `public sealed class WidgetRegistry`:
- Constructor: (IEnumerable<IWidgetDefinition> definitions, IServiceProvider services). Lưu vào Dictionary<string, IWidgetDefinition> theo Key (so sánh không phân biệt hoa thường).
- `public IReadOnlyCollection<IWidgetDefinition> All`
- `public IWidgetDefinition? Find(string key)`
- `public WidgetViewModelBase? Create(WidgetInstance instance)`: tìm definition theo instance.WidgetKey; không thấy thì ghi System.Diagnostics.Debug.WriteLine rồi trả null; thấy thì gọi definition.Create(services, instance).

using cần có: MiniDashboard.Core, MiniDashboard.Models.

Xong thì trả lời đúng một dòng: "Bước 0021 đã xong giờ đợi prompt bước 0022".
````

## Bước 0022 — Dựng DI trong App

````
Bước 0022 — Dựng DI trong App

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: App.xaml.cs

Việc cần làm: THAY TOÀN BỘ App.xaml.cs bằng:

```csharp
using System.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniDashboard.Data;
using MiniDashboard.Helpers;
using MiniDashboard.Services;
using MiniDashboard.ViewModels;

namespace MiniDashboard;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    private TrayService? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            AppPaths.EnsureDirectories();

            var sc = new ServiceCollection();
            sc.AddDbContextFactory<AppDbContext>(o => o.UseSqlite($"Data Source={AppPaths.DbPath}"));
            sc.AddSingleton<ITickService, TickService>();
            sc.AddSingleton<WidgetRegistry>();
            sc.AddSingleton<MainViewModel>();
            sc.AddSingleton<Views.MainWindow>();
            Services = sc.BuildServiceProvider();

            DbInitializer.Initialize(Services.GetRequiredService<IDbContextFactory<AppDbContext>>());

            var window = Services.GetRequiredService<Views.MainWindow>();
            MainWindow = window;
            window.Show();

            _tray = new TrayService(window);
            _tray.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "Mini Dashboard - lỗi khởi động",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        (Services as IDisposable)?.Dispose();
        base.OnExit(e);
    }
}
```

Lưu ý: ở bước này MainViewModel và MainWindow vẫn dùng constructor không tham số cũ nên DI tạo được. Chưa đổi gì ở hai class đó.

Xong thì trả lời đúng một dòng: "Bước 0022 đã xong giờ đợi prompt bước 0023".
````

## Bước 0023 — PageViewModel

````
Bước 0023 — PageViewModel

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: ViewModels/PageViewModel.cs (tạo mới)

Việc cần làm: tạo ViewModels/PageViewModel.cs:

```csharp
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Core;

namespace MiniDashboard.ViewModels;

public class PageViewModel : ObservableObject
{
    public PageViewModel(Guid id, string title, string icon)
    {
        Id = id;
        Title = title;
        Icon = icon;
    }

    public Guid Id { get; }
    public string Title { get; }
    public string Icon { get; }
    public ObservableCollection<WidgetViewModelBase> Widgets { get; } = new();

    public void OnShown()
    {
        foreach (var w in Widgets) w.OnShown();
    }

    public void OnHidden()
    {
        foreach (var w in Widgets) w.OnHidden();
    }

    public void OnTick(DateTime nowUtc)
    {
        foreach (var w in Widgets) w.OnTick(nowUtc);
    }
}
```

Xong thì trả lời đúng một dòng: "Bước 0023 đã xong giờ đợi prompt bước 0024".
````

## Bước 0024 — MainViewModel đọc Page/Widget từ DB

````
Bước 0024 — MainViewModel đọc Page/Widget từ DB

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: ViewModels/MainViewModel.cs, Views/MainWindow.xaml.cs, Views/MainWindow.xaml

Việc cần làm:
1. THAY TOÀN BỘ ViewModels/MainViewModel.cs bằng:

```csharp
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using MiniDashboard.Data;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly WidgetRegistry _registry;

    public ObservableCollection<PageViewModel> Pages { get; } = new();

    [ObservableProperty]
    private PageViewModel? _selectedPage;

    public MainViewModel(IDbContextFactory<AppDbContext> factory, WidgetRegistry registry, ITickService tick)
    {
        _factory = factory;
        _registry = registry;
        tick.Tick += now => SelectedPage?.OnTick(now);
        Load();
    }

    private void Load()
    {
        using var db = _factory.CreateDbContext();
        var pages = db.Pages.Include(p => p.Widgets).OrderBy(p => p.SortOrder).ToList();

        foreach (var p in pages)
        {
            var pvm = new PageViewModel(p.Id, p.Title, p.Icon);
            foreach (var w in p.Widgets.OrderBy(w => w.SortOrder))
            {
                var vm = _registry.Create(w);
                if (vm != null) pvm.Widgets.Add(vm);
            }
            Pages.Add(pvm);
        }

        SelectedPage = Pages.FirstOrDefault();
    }

    partial void OnSelectedPageChanged(PageViewModel? oldValue, PageViewModel? newValue)
    {
        oldValue?.OnHidden();
        newValue?.OnShown();
    }
}
```

2. Trong Views/MainWindow.xaml.cs: đổi constructor thành

```csharp
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        RestoreState();
    }
```
và thêm `using MiniDashboard.ViewModels;` ở đầu file. Giữ nguyên mọi thứ khác.

3. Trong Views/MainWindow.xaml: XÓA khối <Window.DataContext>...</Window.DataContext>. GIỮ NGUYÊN dòng xmlns:vm (sẽ dùng ở bước 0026). Giữ nguyên ContentControl hiện tại (nó sẽ tạm trống, sửa ở bước 0026).

Xong thì trả lời đúng một dòng: "Bước 0024 đã xong giờ đợi prompt bước 0025".
````

## Bước 0025 — Thanh tab trong MainWindow

````
Bước 0025 — Thanh tab trong MainWindow

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Themes/DarkTheme.xaml, Views/MainWindow.xaml

Việc cần làm:
1. Thêm vào Themes/DarkTheme.xaml, TRƯỚC thẻ đóng </ResourceDictionary>:

```xml
  <Style x:Key="TabListBox" TargetType="ListBox">
    <Setter Property="Background" Value="Transparent"/>
    <Setter Property="BorderThickness" Value="0"/>
    <Setter Property="ScrollViewer.HorizontalScrollBarVisibility" Value="Disabled"/>
    <Setter Property="ScrollViewer.VerticalScrollBarVisibility" Value="Disabled"/>
  </Style>

  <Style x:Key="TabListBoxItem" TargetType="ListBoxItem">
    <Setter Property="Foreground" Value="{DynamicResource MutedBrush}"/>
    <Setter Property="FontSize" Value="12"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="ListBoxItem">
          <Border x:Name="Bd" Background="Transparent" BorderBrush="Transparent"
                  BorderThickness="0,0,0,2" Padding="4,8">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
            </Trigger>
            <Trigger Property="IsSelected" Value="True">
              <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
              <Setter TargetName="Bd" Property="BorderBrush" Value="{DynamicResource AccentBrush}"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
```

2. Trong Views/MainWindow.xaml:
   a. Đổi RowDefinitions của Grid trong Border chính thành 3 hàng: Height="36", Height="40", Height="*".
   b. Chèn ListBox này làm hàng 1 (ngay sau Border x:Name="Header"):

```xml
      <ListBox Grid.Row="1" ItemsSource="{Binding Pages}" SelectedItem="{Binding SelectedPage}"
               Style="{DynamicResource TabListBox}" ItemContainerStyle="{DynamicResource TabListBoxItem}">
        <ListBox.ItemsPanel>
          <ItemsPanelTemplate>
            <UniformGrid Rows="1"/>
          </ItemsPanelTemplate>
        </ListBox.ItemsPanel>
        <ListBox.ItemTemplate>
          <DataTemplate>
            <StackPanel Orientation="Horizontal" HorizontalAlignment="Center">
              <TextBlock Text="{Binding Icon}" Margin="0,0,4,0"/>
              <TextBlock Text="{Binding Title}" TextTrimming="CharacterEllipsis"/>
            </StackPanel>
          </DataTemplate>
        </ListBox.ItemTemplate>
      </ListBox>
```

   c. Đổi Grid.Row của ContentControl hiện có từ 1 thành 2.

Xong thì trả lời đúng một dòng: "Bước 0025 đã xong giờ đợi prompt bước 0026".
````

## Bước 0026 — Vùng nội dung Page và WidgetTemplates

````
Bước 0026 — Vùng nội dung Page và WidgetTemplates

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Resources/WidgetTemplates.xaml (tạo mới), App.xaml, Views/MainWindow.xaml

Việc cần làm:
1. Tạo Resources/WidgetTemplates.xaml (tạo thư mục Resources nếu chưa có):

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!-- Mỗi widget thêm một DataTemplate (DataType = ViewModel của widget) vào đây. -->
</ResourceDictionary>
```

2. Trong App.xaml: thêm `<ResourceDictionary Source="Resources/WidgetTemplates.xaml"/>` vào MergedDictionaries, SAU dòng Themes/DarkTheme.xaml.

3. Trong Views/MainWindow.xaml:
   a. Thêm Window.Resources (đặt ngay sau thẻ mở <Window ...>, trước Border chính) chứa template cho PageViewModel:

```xml
  <Window.Resources>
    <DataTemplate DataType="{x:Type vm:PageViewModel}">
      <ScrollViewer VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled">
        <ItemsControl ItemsSource="{Binding Widgets}">
          <ItemsControl.ItemTemplate>
            <DataTemplate>
              <Border Background="{DynamicResource SurfaceBrush}" CornerRadius="10" Margin="8,6" Padding="12">
                <ContentPresenter Content="{Binding}"/>
              </Border>
            </DataTemplate>
          </ItemsControl.ItemTemplate>
        </ItemsControl>
      </ScrollViewer>
    </DataTemplate>
  </Window.Resources>
```

   b. Sửa ContentControl (Grid.Row="2") thành `Content="{Binding SelectedPage}"`.

Xong thì trả lời đúng một dòng: "Bước 0026 đã xong giờ đợi prompt bước 0027".
````

## Bước 0027 — Dừng timer khi cửa sổ ẩn

````
Bước 0027 — Dừng timer khi cửa sổ ẩn

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: ViewModels/MainViewModel.cs, Views/MainWindow.xaml.cs

Việc cần làm:
1. Trong MainViewModel thêm:

```csharp
    private bool _windowActive = true;

    public void SetWindowActive(bool active)
    {
        if (_windowActive == active) return;
        _windowActive = active;
        if (active) SelectedPage?.OnShown();
        else SelectedPage?.OnHidden();
    }
```
   và sửa OnSelectedPageChanged thành:

```csharp
    partial void OnSelectedPageChanged(PageViewModel? oldValue, PageViewModel? newValue)
    {
        oldValue?.OnHidden();
        if (_windowActive) newValue?.OnShown();
    }
```

2. Trong Views/MainWindow.xaml.cs:
   - Constructor đổi thành `MainWindow(MainViewModel viewModel, ITickService tick)`; lưu hai tham số vào field `_viewModel`, `_tick`. Thêm `using MiniDashboard.Services;` nếu chưa có.
   - Sau `RestoreState();` trong constructor thêm:
     `IsVisibleChanged += (_, _) => UpdateActivity();`
     `StateChanged += (_, _) => UpdateActivity();`
   - Thêm method:

```csharp
    private void UpdateActivity()
    {
        bool active = IsVisible && WindowState != WindowState.Minimized;
        _tick.Paused = !active;
        _viewModel.SetWindowActive(active);
    }
```

Xong thì trả lời đúng một dòng: "Bước 0027 đã xong giờ đợi prompt bước 0028".
````

## Bước 0028 — ClockSettings và ClockViewModel

````
Bước 0028 — ClockSettings và ClockViewModel

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Widgets/Clock/ClockSettings.cs, Widgets/Clock/ClockViewModel.cs (tạo mới; tạo thư mục Widgets/Clock)

Việc cần làm:
1. Widgets/Clock/ClockSettings.cs:

```csharp
namespace MiniDashboard.Widgets.Clock;

public class ClockSettings
{
    public bool Use24Hour { get; set; } = true;
    public bool ShowSeconds { get; set; } = true;
}
```

2. Widgets/Clock/ClockViewModel.cs:

```csharp
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Clock;

public partial class ClockViewModel : WidgetViewModelBase
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private readonly ClockSettings _settings;

    [ObservableProperty]
    private string _timeText = "";

    [ObservableProperty]
    private string _dateText = "";

    public ClockViewModel(WidgetInstance instance) : base(instance)
    {
        _settings = GetSettings<ClockSettings>();
        Update(DateTime.UtcNow);
    }

    public override void OnShown() => Update(DateTime.UtcNow);

    public override void OnTick(DateTime nowUtc) => Update(nowUtc);

    private void Update(DateTime nowUtc)
    {
        var local = nowUtc.ToLocalTime();
        string fmt = _settings.Use24Hour
            ? (_settings.ShowSeconds ? "HH:mm:ss" : "HH:mm")
            : (_settings.ShowSeconds ? "h:mm:ss tt" : "h:mm tt");
        TimeText = local.ToString(fmt, CultureInfo.InvariantCulture);
        DateText = local.ToString("dddd, dd/MM/yyyy", Vi);
    }
}
```

Xong thì trả lời đúng một dòng: "Bước 0028 đã xong giờ đợi prompt bước 0029".
````

## Bước 0029 — ClockView

````
Bước 0029 — ClockView

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Widgets/Clock/ClockView.xaml, Widgets/Clock/ClockView.xaml.cs (tạo mới)

Việc cần làm:
1. Widgets/Clock/ClockView.xaml:

```xml
<UserControl x:Class="MiniDashboard.Widgets.Clock.ClockView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <StackPanel HorizontalAlignment="Center">
    <TextBlock Text="{Binding TimeText}" FontSize="44" FontWeight="Light"
               HorizontalAlignment="Center" Foreground="{DynamicResource TextBrush}"/>
    <TextBlock Text="{Binding DateText}" FontSize="13" Margin="0,2,0,0"
               HorizontalAlignment="Center" Foreground="{DynamicResource MutedBrush}"/>
  </StackPanel>
</UserControl>
```

2. Widgets/Clock/ClockView.xaml.cs:

```csharp
using System.Windows.Controls;

namespace MiniDashboard.Widgets.Clock;

public partial class ClockView : UserControl
{
    public ClockView() { InitializeComponent(); }
}
```

Xong thì trả lời đúng một dòng: "Bước 0029 đã xong giờ đợi prompt bước 0030".
````

## Bước 0030 — ClockDefinition, đăng ký DI và DataTemplate

````
Bước 0030 — ClockDefinition, đăng ký DI và DataTemplate

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Widgets/Clock/ClockDefinition.cs (tạo mới), Resources/WidgetTemplates.xaml, App.xaml.cs

Việc cần làm:
1. Widgets/Clock/ClockDefinition.cs:

```csharp
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Clock;

public sealed class ClockDefinition : IWidgetDefinition
{
    public string Key => "clock";
    public string DisplayName => "Đồng hồ";
    public string Icon => "🕒";
    public WidgetSize DefaultSize => WidgetSize.Compact;
    public bool AllowMultiple => true;

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new ClockViewModel(instance);
}
```

2. Resources/WidgetTemplates.xaml: thêm xmlns:clock="clr-namespace:MiniDashboard.Widgets.Clock" vào thẻ gốc, và thay dòng comment bằng (giữ comment cũng được):

```xml
  <DataTemplate DataType="{x:Type clock:ClockViewModel}">
    <clock:ClockView/>
  </DataTemplate>
```

3. App.xaml.cs: thêm `using MiniDashboard.Core;` và `using MiniDashboard.Widgets.Clock;`, rồi thêm dòng sau vào ServiceCollection, TRƯỚC `Services = sc.BuildServiceProvider();`:

```csharp
            sc.AddSingleton<IWidgetDefinition, ClockDefinition>();
```

Xong thì trả lời đúng một dòng: "Bước 0030 đã xong giờ đợi prompt bước 0031".
````

## Bước 0031 — Seed widget Clock vào tab Info

````
Bước 0031 — Seed widget Clock vào tab Info

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Data/DbInitializer.cs

Bối cảnh: seed widget chỉ chạy MỘT lần (dùng cờ trong bảng AppSettings) để nếu sau này người dùng xóa widget thì không bị tự tạo lại.

Việc cần làm:
1. Trong Initialize(), thêm lời gọi `SeedDefaultWidgets(db);` ngay sau `SeedPages(db);`.
2. Thêm vào class:

```csharp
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
```

Xong thì trả lời đúng một dòng: "Bước 0031 đã xong giờ đợi prompt bước 0032".
````

## Bước 0032 — Xóa view placeholder và báo cáo cuối giai đoạn 1

````
Bước 0032 — Xóa view placeholder và báo cáo cuối giai đoạn 1

Luật: chỉ làm bước này · chỉ xóa đúng các file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

Bối cảnh: 3 view placeholder cũ không còn được dùng vì MainViewModel đã đọc Page/Widget từ DB.

Việc cần làm:
1. Tìm trong repo (bỏ bin/obj) xem còn chỗ nào tham chiếu InfoView, TasksView, RelaxView không. Nếu CÒN: DỪNG, báo vị trí, không xóa gì.
2. Nếu không còn: XÓA 6 file: Views/InfoView.xaml, Views/InfoView.xaml.cs, Views/TasksView.xaml, Views/TasksView.xaml.cs, Views/RelaxView.xaml, Views/RelaxView.xaml.cs.
3. Chạy `dotnet build`, báo số error/warning.
4. Liệt kê cây file (bỏ bin/obj) của: Core, Data, Models, Services, ViewModels, Views, Widgets, Resources, Helpers.
5. Báo ngắn gọn (không quá 15 dòng). KHÔNG sửa gì khác, KHÔNG git.

Xong thì thêm đúng một dòng: "Bước 0032 đã xong giờ đợi prompt bước 0033".
````

---

## Kiểm tra bằng tay sau Bước 0032 (bạn tự chạy)

1. Mở app: thanh 4 tab 🕒 Info · ✅ Tasks · 🐾 Companion · 🎧 Relax; tab đang chọn có gạch chân tím. (PASS)
2. Tab Info có đồng hồ giờ lớn + ngày tiếng Việt, số giây nhảy mỗi giây. Ba tab còn lại đang trống (đúng, chưa có widget).(PASS)
3. File `%LocalAppData%\MiniDashboard\minidashboard.db` đã được tạo.(PASS)
4. Bấm **—** (ẩn), đợi vài giây, mở lại từ tray: đồng hồ hiện đúng giờ ngay lập tức.(PASS)
5. Mở Task Manager, để app chạy khi cửa sổ ẩn: CPU của MiniDashboard gần 0%.(PASS)
6. Tắt app, mở lại: vị trí cửa sổ giữ nguyên, đồng hồ không bị tạo thêm cái thứ hai.(PASS)

Nếu đạt: `git add -A` rồi `git commit -m "Phase 1: DB, DI, khung widget, tab, Clock"`. Sau đó cập nhật cột Trạng thái trong `ARCHITECTURE.md` và báo mình để viết tiếp Giai đoạn 2 (SysMonitor), vì các bước sau cần khớp với code thật mà Kilo vừa tạo.
