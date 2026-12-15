# Giai đoạn 1c — Hướng Dọc/Ngang, Chia đôi cửa sổ, ComboBox chọn widget (Bước 0032-8 đến 0032-16)

Làm SAU giai đoạn 1b, TRƯỚC khi làm widget mới.

Kết quả cuối giai đoạn:

- **Bỏ thanh Tabs.** Cửa sổ có 1 hoặc 2 phần (Pane). Mỗi phần có một **ComboBox ở góc dưới trái** liệt kê các widget đang có; chọn widget nào thì phần đó dùng widget đó.
- **Hướng màn hình** (Dọc/Ngang) quy định kích thước tối thiểu khi kéo góc dưới cửa sổ: Dọc 320×420, Ngang 480×300.
- **Chia đôi cửa sổ**: hướng Ngang chia Trái/Phải, hướng Dọc chia Trên/Dưới. Giữa hai phần có **thanh ngăn kéo được**; widget **scale theo kích thước phần chứa nó**.
- Hướng và Chia đôi nằm trong Cài đặt, dùng chung cơ chế xem trước và **Lưu / Không lưu** của giai đoạn 1b.

## Các quyết định thiết kế (để bạn biết trước)

| Vấn đề | Cách làm |
|---|---|
| Đổi hướng thì cửa sổ thế nào? | Áp kích thước tối thiểu mới và **đổi chỗ chiều rộng ↔ chiều cao** (360×540 ↔ 540×360). Bấm Không lưu thì đổi lại như cũ. |
| Widget "scale" | Mỗi widget khai báo kích thước thiết kế (`DesignWidth/DesignHeight`). Khung Pane đặt widget trong `Viewbox` nên phóng/thu **đồng đều** theo Pane; nếu tỉ lệ khung khác tỉ lệ thiết kế thì có dải trống hai bên. |
| Chọn trùng widget ở hai phần | Widget cho phép nhiều bản (`AllowMultiple`, như Đồng hồ) thì hiện được ở cả hai phần. Widget không cho (vd thú cưng sau này) thì **hoán đổi** với phần kia. |
| Hiện chỉ có 1 widget (Đồng hồ) | Bật chia đôi thì phần 2 cũng là Đồng hồ (để bạn thử bố cục). Widget mới sau này tự xuất hiện trong ComboBox. |
| Lưu ở đâu | `AppSettings`: `layout.orientation`, `layout.split`, `layout.ratio` (tỉ lệ thanh ngăn), `layout.pane1`, `layout.pane2`, `widget.<key>.settings`. |
| Cái nào lưu ngay, cái nào qua Lưu/Không lưu | Hướng và Chia đôi: qua Lưu/Không lưu. Chọn widget bằng ComboBox và kéo thanh ngăn: **lưu ngay** (thao tác trực tiếp). |
| Tabs, bảng `Pages` và `WidgetInstances` | Không còn dùng. Bảng giữ nguyên trong DB (chưa dọn) để tránh migration; ghi chú là nợ kỹ thuật trong `ARCHITECTURE.md`. |

Cách dùng giống các giai đoạn trước: mỗi bước một task mới trong Kilo, dán nguyên khối, chờ dòng "đã xong", rồi commit.

> Từ bước 0032-10 đến 0032-13, cửa sổ chính tạm trống nội dung (đang chuyển giao diện). Từ bước 0032-14 mới hiện lại.

---

## Bước 0032-8 — Kiểu dữ liệu nền tảng và kho cài đặt

````
Bước 0032-8 — Kiểu nền tảng: hướng màn hình, kích thước tối thiểu, lựa chọn widget, kho AppSettings

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Core/DisplayOrientation.cs, Core/LayoutMetrics.cs, Core/WidgetChoice.cs, Services/AppSettingsStore.cs (tạo mới); Core/IWidgetDefinition.cs, Widgets/Clock/ClockDefinition.cs (sửa)

Việc cần làm:
1. Tạo Core/DisplayOrientation.cs:

```csharp
namespace MiniDashboard.Core;

public enum DisplayOrientation
{
    Portrait = 0,   // Dọc
    Landscape = 1   // Ngang
}
```

2. Tạo Core/LayoutMetrics.cs:

```csharp
namespace MiniDashboard.Core;

public static class LayoutMetrics
{
    public static (double MinWidth, double MinHeight) MinSize(DisplayOrientation orientation) =>
        orientation == DisplayOrientation.Landscape ? (480, 300) : (320, 420);
}
```

3. Tạo Core/WidgetChoice.cs:

```csharp
namespace MiniDashboard.Core;

public sealed record WidgetChoice(string Key, string DisplayName, string Icon);
```

4. Tạo Services/AppSettingsStore.cs:

```csharp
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
```

5. Sửa Core/IWidgetDefinition.cs: thêm 2 thành viên vào BÊN TRONG interface (giữ nguyên các thành viên cũ). Đây là default interface member nên các class đang implement không bị lỗi:

```csharp
    /// <summary>Kích thước "thiết kế" của widget. Khung Pane scale widget theo tỉ lệ này.</summary>
    double DesignWidth => 300;
    double DesignHeight => 200;
```

6. Sửa Widgets/Clock/ClockDefinition.cs: thêm 2 dòng vào class (giữ nguyên các thành viên cũ):

```csharp
    public double DesignWidth => 260;
    public double DesignHeight => 120;
```

Xong thì trả lời đúng một dòng: "Bước 0032-8 đã xong giờ đợi prompt bước 0032-9".
````

## Bước 0032-9 — PaneViewModel và LayoutViewModel

````
Bước 0032-9 — PaneViewModel và LayoutViewModel

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: ViewModels/PaneViewModel.cs, ViewModels/LayoutViewModel.cs (tạo mới)

Bối cảnh: LayoutViewModel giữ trạng thái bố cục (hướng, chia đôi, tỉ lệ thanh ngăn) và 2 PaneViewModel. Mỗi pane hiện đúng một widget, chọn bằng ComboBox. Widget được tạo từ WidgetRegistry bằng một WidgetInstance TẠO TRONG BỘ NHỚ (không ghi bảng WidgetInstances); SettingsJson lưu ở AppSettings khóa `widget.<key>.settings`.

Việc cần làm:
1. Tạo ViewModels/PaneViewModel.cs:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Core;
using MiniDashboard.Models;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public partial class PaneViewModel : ObservableObject
{
    private readonly LayoutViewModel _owner;
    private readonly WidgetRegistry _registry;
    private readonly IAppSettingsStore _store;
    private bool _suspend;

    public PaneViewModel(LayoutViewModel owner, WidgetRegistry registry, IAppSettingsStore store)
    {
        _owner = owner;
        _registry = registry;
        _store = store;
        Choices = registry.All.Select(d => new WidgetChoice(d.Key, d.DisplayName, d.Icon)).ToList();
    }

    public IReadOnlyList<WidgetChoice> Choices { get; }

    public string? CurrentKey { get; private set; }

    public bool IsActive { get; private set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWidget))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private WidgetViewModelBase? _widget;

    [ObservableProperty]
    private WidgetChoice? _selectedChoice;

    [ObservableProperty]
    private double _designWidth = 300;

    [ObservableProperty]
    private double _designHeight = 200;

    public bool HasWidget => Widget is not null;
    public bool IsEmpty => Widget is null;

    partial void OnSelectedChoiceChanged(WidgetChoice? value)
    {
        if (_suspend || value is null) return;
        _owner.UserPickedWidget(this, value.Key);   // người dùng chọn trong ComboBox
    }

    /// <summary>Đặt widget cho pane (không lưu DB). Cập nhật ComboBox mà không kích hoạt lại sự kiện chọn.</summary>
    public void SetWidget(string? key)
    {
        Remember(key);
        Rebuild();
    }

    /// <summary>Chỉ nhớ key và cập nhật ComboBox, chưa tạo widget.</summary>
    public void Remember(string? key)
    {
        CurrentKey = key;
        _suspend = true;
        SelectedChoice = key is null ? null : Choices.FirstOrDefault(c => c.Key == key);
        _suspend = false;
    }

    public void Activate(string? key)
    {
        IsActive = true;
        SetWidget(key);
    }

    public void Deactivate()
    {
        IsActive = false;
        Rebuild();   // giải phóng widget, vẫn giữ CurrentKey
    }

    public void OnShown() { if (IsActive) Widget?.OnShown(); }

    public void OnHidden() { if (IsActive) Widget?.OnHidden(); }

    public void OnTick(DateTime nowUtc) { if (IsActive) Widget?.OnTick(nowUtc); }

    private void Rebuild()
    {
        var old = Widget;
        Widget = null;
        if (old != null)
        {
            old.OnHidden();
            old.Dispose();
        }

        if (!IsActive || CurrentKey is null) return;

        var def = _registry.Find(CurrentKey);
        if (def is null) return;

        string settingsKey = $"widget.{CurrentKey}.settings";
        var instance = new WidgetInstance
        {
            WidgetKey = CurrentKey,
            Size = def.DefaultSize,
            SettingsJson = _store.Get(settingsKey) ?? "{}"
        };

        var vm = _registry.Create(instance);
        if (vm is null) return;

        vm.SettingsChanged += w => _store.Set(settingsKey, w.Instance.SettingsJson);

        DesignWidth = def.DesignWidth;
        DesignHeight = def.DesignHeight;
        Widget = vm;

        if (_owner.WindowActive) vm.OnShown();
    }
}
```

2. Tạo ViewModels/LayoutViewModel.cs:

```csharp
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Core;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public readonly record struct LayoutSnapshot(DisplayOrientation Orientation, bool IsSplit);

public partial class LayoutViewModel : ObservableObject
{
    private const string KeyOrientation = "layout.orientation";
    private const string KeySplit = "layout.split";
    private const string KeyRatio = "layout.ratio";
    private const string KeyPane1 = "layout.pane1";
    private const string KeyPane2 = "layout.pane2";

    private readonly IAppSettingsStore _store;
    private readonly WidgetRegistry _registry;
    private bool _windowActive = true;
    private bool _loading;

    public LayoutViewModel(IAppSettingsStore store, WidgetRegistry registry, ITickService tick)
    {
        _store = store;
        _registry = registry;
        Pane1 = new PaneViewModel(this, registry, store);
        Pane2 = new PaneViewModel(this, registry, store);
        tick.Tick += now =>
        {
            Pane1.OnTick(now);
            Pane2.OnTick(now);
        };
    }

    public PaneViewModel Pane1 { get; }
    public PaneViewModel Pane2 { get; }

    public bool WindowActive => _windowActive;

    /// <summary>Giá trị Hướng/Chia đôi đã lưu trong DB.</summary>
    public LayoutSnapshot Saved { get; private set; } = new(DisplayOrientation.Portrait, false);

    public bool IsLandscape => Orientation == DisplayOrientation.Landscape;

    [ObservableProperty]
    private DisplayOrientation _orientation = DisplayOrientation.Portrait;

    [ObservableProperty]
    private bool _isSplit;

    /// <summary>Tỉ lệ kích thước của phần 1 so với tổng hai phần (0.2 - 0.8).</summary>
    [ObservableProperty]
    private double _splitRatio = 0.5;

    partial void OnOrientationChanged(DisplayOrientation value) => OnPropertyChanged(nameof(IsLandscape));

    partial void OnIsSplitChanged(bool value)
    {
        if (!_loading) ApplyPane2();
    }

    public void Load()
    {
        _loading = true;

        var orientation = _store.Get(KeyOrientation) == nameof(DisplayOrientation.Landscape)
            ? DisplayOrientation.Landscape
            : DisplayOrientation.Portrait;
        bool split = _store.Get(KeySplit) == "true";
        double ratio = double.TryParse(_store.Get(KeyRatio), NumberStyles.Float, CultureInfo.InvariantCulture, out var r)
            ? Math.Clamp(r, 0.2, 0.8)
            : 0.5;

        Saved = new LayoutSnapshot(orientation, split);
        Orientation = orientation;
        SplitRatio = ratio;
        IsSplit = split;

        string? k1 = ValidKey(_store.Get(KeyPane1)) ?? _registry.All.FirstOrDefault()?.Key;
        Pane1.SetWidget(k1);
        Pane2.Remember(ValidKey(_store.Get(KeyPane2)));

        _loading = false;
        ApplyPane2();
    }

    /// <summary>Xem trước, KHÔNG lưu DB.</summary>
    public void Preview(DisplayOrientation orientation, bool split)
    {
        Orientation = orientation;
        IsSplit = split;
    }

    /// <summary>Xem trước + lưu DB.</summary>
    public void Commit(DisplayOrientation orientation, bool split)
    {
        Preview(orientation, split);
        _store.Set(KeyOrientation, orientation.ToString());
        _store.Set(KeySplit, split ? "true" : "false");
        Saved = new LayoutSnapshot(orientation, split);
        PersistPanes();
    }

    public void PersistRatio() =>
        _store.Set(KeyRatio, SplitRatio.ToString("0.####", CultureInfo.InvariantCulture));

    public void SetWindowActive(bool active)
    {
        _windowActive = active;
        if (active)
        {
            Pane1.OnShown();
            Pane2.OnShown();
        }
        else
        {
            Pane1.OnHidden();
            Pane2.OnHidden();
        }
    }

    /// <summary>Người dùng chọn widget trong ComboBox của một pane.</summary>
    internal void UserPickedWidget(PaneViewModel pane, string key)
    {
        var other = ReferenceEquals(pane, Pane1) ? Pane2 : Pane1;
        var def = _registry.Find(key);

        // Widget không cho nhiều bản: nếu pane kia đang dùng thì hoán đổi.
        if (def is not null && !def.AllowMultiple && other.IsActive && other.CurrentKey == key)
            other.SetWidget(pane.CurrentKey);

        pane.SetWidget(key);
        PersistPanes();
    }

    private void ApplyPane2()
    {
        if (!IsSplit)
        {
            Pane2.Deactivate();
            return;
        }

        string? key = Pane2.CurrentKey;
        bool duplicateNotAllowed =
            key is not null && key == Pane1.CurrentKey && !(_registry.Find(key)?.AllowMultiple ?? false);

        if (ValidKey(key) is null || duplicateNotAllowed)
            key = PickDefaultForPane2();

        Pane2.Activate(key);
    }

    private string? PickDefaultForPane2()
    {
        var other = _registry.All.FirstOrDefault(d => d.Key != Pane1.CurrentKey);
        if (other != null) return other.Key;

        var same = Pane1.CurrentKey is null ? null : _registry.Find(Pane1.CurrentKey);
        return same is { AllowMultiple: true } ? same.Key : null;
    }

    private string? ValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && _registry.Find(key) is not null ? key : null;

    private void PersistPanes()
    {
        _store.Set(KeyPane1, Pane1.CurrentKey ?? "");
        _store.Set(KeyPane2, Pane2.CurrentKey ?? "");
    }
}
```

Xong thì trả lời đúng một dòng: "Bước 0032-9 đã xong giờ đợi prompt bước 0032-10".
````

## Bước 0032-10 — Đăng ký DI và đơn giản hóa MainViewModel

````
Bước 0032-10 — Đăng ký DI, nạp bố cục lúc khởi động, MainViewModel chỉ còn giữ Layout

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: App.xaml.cs, ViewModels/MainViewModel.cs

Việc cần làm:
1. App.xaml.cs:
   a. Thêm 2 dòng đăng ký vào ServiceCollection, trước `Services = sc.BuildServiceProvider();`:

```csharp
            sc.AddSingleton<IAppSettingsStore, AppSettingsStore>();
            sc.AddSingleton<LayoutViewModel>();
```

   b. Ngay SAU dòng `Services.GetRequiredService<IThemeService>().Load();` và TRƯỚC dòng tạo MainWindow, thêm:

```csharp
            Services.GetRequiredService<LayoutViewModel>().Load();
```

2. THAY TOÀN BỘ ViewModels/MainViewModel.cs bằng:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;

namespace MiniDashboard.ViewModels;

public class MainViewModel : ObservableObject
{
    public MainViewModel(LayoutViewModel layout) => Layout = layout;

    public LayoutViewModel Layout { get; }

    public void SetWindowActive(bool active) => Layout.SetWindowActive(active);
}
```

3. KHÔNG xóa ViewModels/PageViewModel.cs ở bước này (MainWindow.xaml còn tham chiếu nó, sẽ xử lý ở bước 0032-14). Các binding Pages/SelectedPage trong MainWindow.xaml sẽ tạm báo lỗi binding lúc chạy; cửa sổ tạm trống. Điều đó là bình thường.

Xong thì trả lời đúng một dòng: "Bước 0032-10 đã xong giờ đợi prompt bước 0032-11".
````

## Bước 0032-11 — Style cho ComboBox và thanh ngăn

````
Bước 0032-11 — Style ComboBox, ComboBoxItem và GridSplitter

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Themes/PaneStyles.xaml (tạo mới), App.xaml

Việc cần làm:
1. Tạo Themes/PaneStyles.xaml:

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

  <Style x:Key="PaneComboBoxItem" TargetType="ComboBoxItem">
    <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="ComboBoxItem">
          <Border x:Name="Bd" Background="Transparent" CornerRadius="4" Padding="10,6">
            <ContentPresenter/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsHighlighted" Value="True">
              <Setter TargetName="Bd" Property="Background" Value="{DynamicResource BorderBrush}"/>
            </Trigger>
            <Trigger Property="IsSelected" Value="True">
              <Setter Property="FontWeight" Value="SemiBold"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key="PaneComboBox" TargetType="ComboBox">
    <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
    <Setter Property="FontSize" Value="12"/>
    <Setter Property="Height" Value="26"/>
    <Setter Property="MinWidth" Value="150"/>
    <Setter Property="ItemContainerStyle" Value="{StaticResource PaneComboBoxItem}"/>
    <Setter Property="ScrollViewer.HorizontalScrollBarVisibility" Value="Disabled"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="ComboBox">
          <Grid>
            <ToggleButton x:Name="Toggle" Focusable="False" ClickMode="Press"
                          IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
              <ToggleButton.Template>
                <ControlTemplate TargetType="ToggleButton">
                  <Border Background="{DynamicResource SurfaceBrush}" BorderBrush="{DynamicResource BorderBrush}"
                          BorderThickness="1" CornerRadius="6">
                    <Path Data="M 0 0 L 4 4 L 8 0" Stroke="{DynamicResource MutedBrush}" StrokeThickness="1.5"
                          HorizontalAlignment="Right" VerticalAlignment="Center" Margin="0,0,8,0"/>
                  </Border>
                </ControlTemplate>
              </ToggleButton.Template>
            </ToggleButton>
            <TextBlock x:Name="Hint" Text="Chọn widget…" Margin="10,0,26,0" VerticalAlignment="Center"
                       Foreground="{DynamicResource MutedBrush}" IsHitTestVisible="False" Visibility="Collapsed"/>
            <ContentPresenter IsHitTestVisible="False" Margin="10,0,26,0" VerticalAlignment="Center"
                              HorizontalAlignment="Left"
                              Content="{TemplateBinding SelectionBoxItem}"
                              ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"/>
            <Popup x:Name="PART_Popup" Placement="Top" AllowsTransparency="True" Focusable="False"
                   IsOpen="{TemplateBinding IsDropDownOpen}" PopupAnimation="Fade">
              <Border MinWidth="{TemplateBinding ActualWidth}" MaxHeight="{TemplateBinding MaxDropDownHeight}"
                      Background="{DynamicResource SolidBgBrush}" BorderBrush="{DynamicResource BorderBrush}"
                      BorderThickness="1" CornerRadius="6" Padding="4" Margin="0,0,0,4">
                <ScrollViewer>
                  <StackPanel IsItemsHost="True" KeyboardNavigation.DirectionalNavigation="Contained"/>
                </ScrollViewer>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property="SelectedIndex" Value="-1">
              <Setter TargetName="Hint" Property="Visibility" Value="Visible"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key="PaneSplitter" TargetType="GridSplitter">
    <Setter Property="Background" Value="Transparent"/>
    <Setter Property="ShowsPreview" Value="False"/>
    <Setter Property="Focusable" Value="False"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="GridSplitter">
          <Grid Background="Transparent">
            <Border x:Name="Line" Margin="2" CornerRadius="2" Background="{DynamicResource BorderBrush}"/>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="Line" Property="Background" Value="{DynamicResource AccentBrush}"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>
```

2. App.xaml: thêm `<ResourceDictionary Source="Themes/PaneStyles.xaml"/>` vào MergedDictionaries, SAU dòng Themes/DarkTheme.xaml (giữ nguyên các dòng khác).

Xong thì trả lời đúng một dòng: "Bước 0032-11 đã xong giờ đợi prompt bước 0032-12".
````

## Bước 0032-12 — PaneView (một phần cửa sổ)

````
Bước 0032-12 — PaneView: khung widget có ComboBox ở góc dưới trái

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Controls/PaneView.xaml, Controls/PaneView.xaml.cs (tạo mới; tạo thư mục Controls nếu chưa có)

Bối cảnh: DataContext của PaneView là một PaneViewModel. Widget được đặt trong Viewbox nên scale đồng đều theo kích thước khung. Widget hiển thị nhờ DataTemplate theo kiểu ViewModel (Resources/WidgetTemplates.xaml, đã có).

Việc cần làm:
1. Tạo Controls/PaneView.xaml:

```xml
<UserControl x:Class="MiniDashboard.Controls.PaneView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <UserControl.Resources>
    <BooleanToVisibilityConverter x:Key="BoolToVis"/>
  </UserControl.Resources>

  <Grid>
    <Grid.RowDefinitions>
      <RowDefinition Height="*"/>
      <RowDefinition Height="34"/>
    </Grid.RowDefinitions>

    <Border Grid.Row="0" Margin="8,8,8,0" CornerRadius="10" ClipToBounds="True"
            Background="{DynamicResource SurfaceBrush}">
      <Grid>
        <Viewbox Stretch="Uniform" Margin="10"
                 Visibility="{Binding HasWidget, Converter={StaticResource BoolToVis}}">
          <Grid Width="{Binding DesignWidth}" Height="{Binding DesignHeight}">
            <ContentPresenter Content="{Binding Widget}"/>
          </Grid>
        </Viewbox>

        <TextBlock Text="Chọn widget ở danh sách bên dưới" TextWrapping="Wrap" TextAlignment="Center"
                   HorizontalAlignment="Center" VerticalAlignment="Center" Margin="16"
                   Foreground="{DynamicResource MutedBrush}"
                   Visibility="{Binding IsEmpty, Converter={StaticResource BoolToVis}}"/>
      </Grid>
    </Border>

    <ComboBox Grid.Row="1" HorizontalAlignment="Left" VerticalAlignment="Center" Margin="8,0,8,0"
              Style="{DynamicResource PaneComboBox}"
              ItemsSource="{Binding Choices}"
              SelectedItem="{Binding SelectedChoice, Mode=TwoWay}">
      <ComboBox.ItemTemplate>
        <DataTemplate>
          <StackPanel Orientation="Horizontal">
            <TextBlock Text="{Binding Icon}" Margin="0,0,6,0"/>
            <TextBlock Text="{Binding DisplayName}"/>
          </StackPanel>
        </DataTemplate>
      </ComboBox.ItemTemplate>
    </ComboBox>
  </Grid>
</UserControl>
```

2. Tạo Controls/PaneView.xaml.cs:

```csharp
using System.Windows.Controls;

namespace MiniDashboard.Controls;

public partial class PaneView : UserControl
{
    public PaneView() { InitializeComponent(); }
}
```

Xong thì trả lời đúng một dòng: "Bước 0032-12 đã xong giờ đợi prompt bước 0032-13".
````

## Bước 0032-13 — PaneLayoutView (1 hoặc 2 phần, thanh ngăn kéo được)

````
Bước 0032-13 — PaneLayoutView: sắp xếp 1 hoặc 2 phần và thanh ngăn kéo được

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Controls/PaneLayoutView.xaml, Controls/PaneLayoutView.xaml.cs (tạo mới)

Bối cảnh: DataContext của PaneLayoutView là LayoutViewModel. Việc sắp xếp hàng/cột là logic thuần giao diện nên đặt trong code-behind của control này.
- Không chia đôi: chỉ hiện PaneA, chiếm toàn bộ.
- Chia đôi + Ngang: 3 cột [PaneA | thanh ngăn | PaneB] (Trái/Phải).
- Chia đôi + Dọc: 3 hàng [PaneA / thanh ngăn / PaneB] (Trên/Dưới).
Tỉ lệ ban đầu lấy từ LayoutViewModel.SplitRatio (hai phần dùng đơn vị Star); kéo xong thì lưu lại tỉ lệ.

Việc cần làm:
1. Tạo Controls/PaneLayoutView.xaml:

```xml
<UserControl x:Class="MiniDashboard.Controls.PaneLayoutView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:ctl="clr-namespace:MiniDashboard.Controls">
  <Grid x:Name="Root">
    <ctl:PaneView x:Name="PaneA" DataContext="{Binding Pane1}"/>
    <GridSplitter x:Name="Splitter" Style="{DynamicResource PaneSplitter}"
                  ResizeBehavior="PreviousAndNext" Visibility="Collapsed"/>
    <ctl:PaneView x:Name="PaneB" DataContext="{Binding Pane2}" Visibility="Collapsed"/>
  </Grid>
</UserControl>
```

2. Tạo Controls/PaneLayoutView.xaml.cs:

```csharp
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Controls;

public partial class PaneLayoutView : UserControl
{
    private const double MinPaneWidth = 140;
    private const double MinPaneHeight = 120;
    private const double SplitterThickness = 6;

    public PaneLayoutView()
    {
        InitializeComponent();
        DataContextChanged += (_, e) => Hook(e.OldValue as LayoutViewModel, e.NewValue as LayoutViewModel);
        Splitter.DragCompleted += Splitter_DragCompleted;
    }

    private void Hook(LayoutViewModel? oldVm, LayoutViewModel? newVm)
    {
        if (oldVm != null) oldVm.PropertyChanged -= OnLayoutChanged;
        if (newVm != null)
        {
            newVm.PropertyChanged += OnLayoutChanged;
            ApplyLayout();
        }
    }

    private void OnLayoutChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LayoutViewModel.IsSplit) or nameof(LayoutViewModel.Orientation))
            ApplyLayout();
    }

    private void ApplyLayout()
    {
        if (DataContext is not LayoutViewModel vm) return;

        Root.ColumnDefinitions.Clear();
        Root.RowDefinitions.Clear();
        Grid.SetRow(PaneA, 0);
        Grid.SetColumn(PaneA, 0);

        if (!vm.IsSplit)
        {
            PaneB.Visibility = Visibility.Collapsed;
            Splitter.Visibility = Visibility.Collapsed;
            return;
        }

        PaneB.Visibility = Visibility.Visible;
        Splitter.Visibility = Visibility.Visible;
        double r = Math.Clamp(vm.SplitRatio, 0.2, 0.8);

        if (vm.IsLandscape)
        {
            // Trái | Phải
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(r, GridUnitType.Star), MinWidth = MinPaneWidth });
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - r, GridUnitType.Star), MinWidth = MinPaneWidth });

            Grid.SetRow(Splitter, 0);
            Grid.SetColumn(Splitter, 1);
            Grid.SetRow(PaneB, 0);
            Grid.SetColumn(PaneB, 2);

            Splitter.ResizeDirection = GridResizeDirection.Columns;
            Splitter.Width = SplitterThickness;
            Splitter.Height = double.NaN;
            Splitter.HorizontalAlignment = HorizontalAlignment.Center;
            Splitter.VerticalAlignment = VerticalAlignment.Stretch;
        }
        else
        {
            // Trên / Dưới
            Root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(r, GridUnitType.Star), MinHeight = MinPaneHeight });
            Root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1 - r, GridUnitType.Star), MinHeight = MinPaneHeight });

            Grid.SetColumn(Splitter, 0);
            Grid.SetRow(Splitter, 1);
            Grid.SetColumn(PaneB, 0);
            Grid.SetRow(PaneB, 2);

            Splitter.ResizeDirection = GridResizeDirection.Rows;
            Splitter.Height = SplitterThickness;
            Splitter.Width = double.NaN;
            Splitter.HorizontalAlignment = HorizontalAlignment.Stretch;
            Splitter.VerticalAlignment = VerticalAlignment.Center;
        }
    }

    private void Splitter_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (DataContext is not LayoutViewModel vm || !vm.IsSplit) return;
        if (Root.ColumnDefinitions.Count < 3 && Root.RowDefinitions.Count < 3) return;

        double a = vm.IsLandscape ? Root.ColumnDefinitions[0].ActualWidth : Root.RowDefinitions[0].ActualHeight;
        double b = vm.IsLandscape ? Root.ColumnDefinitions[2].ActualWidth : Root.RowDefinitions[2].ActualHeight;
        if (a + b <= 0) return;

        vm.SplitRatio = Math.Clamp(a / (a + b), 0.2, 0.8);
        vm.PersistRatio();
    }
}
```

Xong thì trả lời đúng một dòng: "Bước 0032-13 đã xong giờ đợi prompt bước 0032-14".
````

## Bước 0032-14 — MainWindow dùng bố cục mới (bỏ Tabs, đổi kích thước tối thiểu theo hướng)

````
Bước 0032-14 — MainWindow dùng PaneLayoutView, bỏ Tabs, kích thước tối thiểu theo hướng

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Views/MainWindow.xaml, Views/MainWindow.xaml.cs; XÓA ViewModels/PageViewModel.cs

Bối cảnh: bỏ thanh tab và template của PageViewModel; thay bằng PaneLayoutView. Giữ nguyên toàn bộ TitleBar (nút ⚙ 📌 — ☐, phóng to, tự ẩn), tên các phần tử (RootBorder, HeaderRow, Header, HotZone, MaximizeButton). Hướng màn hình quyết định MinWidth/MinHeight; khi hướng đổi thì đổi chỗ Width ↔ Height của cửa sổ.

Việc cần làm:
1. GHI ĐÈ TOÀN BỘ Views/MainWindow.xaml:

```xml
<Window x:Class="MiniDashboard.Views.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:ctl="clr-namespace:MiniDashboard.Controls"
        Title="Mini Dashboard" Height="540" Width="360"
        MinWidth="320" MinHeight="420"
        WindowStyle="None" AllowsTransparency="True" Background="Transparent"
        ResizeMode="CanResizeWithGrip" WindowStartupLocation="CenterScreen">
  <Border x:Name="RootBorder" Background="{DynamicResource BgBrush}" CornerRadius="12"
          BorderBrush="{DynamicResource BorderBrush}" BorderThickness="1">
    <Grid>
      <Grid.RowDefinitions>
        <RowDefinition x:Name="HeaderRow" Height="36"/>
        <RowDefinition Height="*"/>
      </Grid.RowDefinitions>

      <Border x:Name="Header" Grid.RowSpan="2" VerticalAlignment="Top" Height="36" Panel.ZIndex="10"
              Background="{DynamicResource HeaderBrush}" CornerRadius="12,12,0,0"
              MouseLeftButtonDown="Header_MouseLeftButtonDown"
              MouseEnter="Header_MouseEnter" MouseLeave="Header_MouseLeave">
        <Grid>
          <TextBlock Text="Mini Dashboard" Foreground="{DynamicResource TextBrush}"
                     VerticalAlignment="Center" Margin="12,0" FontWeight="SemiBold"/>
          <StackPanel Orientation="Horizontal" HorizontalAlignment="Right" Margin="0,0,8,0">
            <Button Content="⚙" ToolTip="Cài đặt" Click="Settings_Click" Style="{DynamicResource HeaderBtn}"/>
            <Button Content="📌" ToolTip="Ghim trên cùng" Click="Pin_Click" Style="{DynamicResource HeaderBtn}"/>
            <Button Content="—" ToolTip="Thu xuống khay hệ thống" Click="Minimize_Click" Style="{DynamicResource HeaderBtn}"/>
            <Button x:Name="MaximizeButton" Content="☐" ToolTip="Phóng to" Click="Maximize_Click" Style="{DynamicResource HeaderBtn}"/>
          </StackPanel>
        </Grid>
      </Border>

      <Border x:Name="HotZone" Grid.RowSpan="2" VerticalAlignment="Top" Height="4"
              Background="Transparent" Panel.ZIndex="11" Visibility="Collapsed"
              MouseEnter="HotZone_MouseEnter"/>

      <ctl:PaneLayoutView Grid.Row="1" DataContext="{Binding Layout}"/>
    </Grid>
  </Border>
</Window>
```

2. GHI ĐÈ TOÀN BỘ Views/MainWindow.xaml.cs:

```csharp
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using MiniDashboard.Core;
using MiniDashboard.Helpers;
using MiniDashboard.Services;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Views;

public partial class MainWindow : Window
{
    private readonly WindowStateService _windowState = new();
    private readonly MainViewModel _viewModel;
    private readonly ITickService _tick;
    private readonly DispatcherTimer _hideTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    public MainWindow(MainViewModel viewModel, ITickService tick)
    {
        _viewModel = viewModel;
        _tick = tick;

        InitializeComponent();
        DataContext = viewModel;
        MaximizeHook.Attach(this);

        ApplyOrientation(viewModel.Layout.Orientation, swapSize: false);
        viewModel.Layout.PropertyChanged += OnLayoutPropertyChanged;

        StateChanged += (_, _) => ApplyWindowStateVisuals();
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            if (WindowState == WindowState.Maximized && !Header.IsMouseOver)
                HideHeader();
        };

        RestoreState();

        IsVisibleChanged += (_, _) => UpdateActivity();
        StateChanged += (_, _) => UpdateActivity();
    }

    private void OnLayoutPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LayoutViewModel.Orientation))
            ApplyOrientation(_viewModel.Layout.Orientation, swapSize: true);
    }

    /// <summary>Áp kích thước tối thiểu theo hướng; khi hướng đổi thì đổi chỗ Width ↔ Height.</summary>
    private void ApplyOrientation(DisplayOrientation orientation, bool swapSize)
    {
        var (minW, minH) = LayoutMetrics.MinSize(orientation);
        MinWidth = minW;
        MinHeight = minH;

        if (WindowState != WindowState.Normal) return;

        if (swapSize)
        {
            double w = Width, h = Height;
            Width = Math.Max(minW, h);
            Height = Math.Max(minH, w);
        }
        else
        {
            Width = Math.Max(Width, minW);
            Height = Math.Max(Height, minH);
        }
    }

    private void RestoreState()
    {
        var s = _windowState.Load();
        Topmost = s.Topmost;

        double vl = SystemParameters.VirtualScreenLeft;
        double vt = SystemParameters.VirtualScreenTop;
        double vr = vl + SystemParameters.VirtualScreenWidth;
        double vb = vt + SystemParameters.VirtualScreenHeight;

        bool onScreen =
            s.Width >= MinWidth && s.Height >= MinHeight &&
            s.Left + s.Width > vl + 60 && s.Left < vr - 60 &&
            s.Top >= vt - 10 && s.Top < vb - 40;

        if (!onScreen) return; // giữ CenterScreen mặc định trong XAML

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = s.Left;
        Top = s.Top;
        Width = s.Width;
        Height = s.Height;
    }

    private void SaveState()
    {
        var b = WindowState == WindowState.Normal
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;
        _windowState.Save(new WindowStateService.State(b.Left, b.Top, b.Width, b.Height, Topmost));
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        SaveState();
        base.OnClosing(e);
    }

    private void UpdateActivity()
    {
        bool active = IsVisible && WindowState != WindowState.Minimized;
        _tick.Paused = !active;
        _viewModel.SetWindowActive(active);
    }

    private void ApplyWindowStateVisuals()
    {
        bool max = WindowState == WindowState.Maximized;

        RootBorder.CornerRadius = max ? new CornerRadius(0) : new CornerRadius(12);
        RootBorder.BorderThickness = max ? new Thickness(0) : new Thickness(1);
        Header.CornerRadius = max ? new CornerRadius(0) : new CornerRadius(12, 12, 0, 0);

        MaximizeButton.Content = max ? "❐" : "☐";
        MaximizeButton.ToolTip = max ? "Khôi phục" : "Phóng to";

        HeaderRow.Height = max ? new GridLength(0) : new GridLength(36);
        _hideTimer.Stop();
        if (max)
        {
            HideHeader();
        }
        else
        {
            HotZone.Visibility = Visibility.Collapsed;
            Header.Visibility = Visibility.Visible;
        }
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void ShowHeader()
    {
        _hideTimer.Stop();
        HotZone.Visibility = Visibility.Collapsed;
        Header.Visibility = Visibility.Visible;
    }

    private void HideHeader()
    {
        Header.Visibility = Visibility.Collapsed;
        HotZone.Visibility = Visibility.Visible;
    }

    private void HotZone_MouseEnter(object sender, MouseEventArgs e)
    {
        ShowHeader();
        _hideTimer.Start();
    }

    private void Header_MouseEnter(object sender, MouseEventArgs e) => _hideTimer.Stop();

    private void Header_MouseLeave(object sender, MouseEventArgs e)
    {
        if (WindowState == WindowState.Maximized) _hideTimer.Start();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;

        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        if (WindowState == WindowState.Normal) DragMove();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var vm = App.Services.GetRequiredService<SettingsViewModel>();
        var win = new SettingsWindow(vm) { Owner = this };
        WindowPlacement.PlaceBeside(win, this);
        win.ShowDialog();
    }

    private void Pin_Click(object sender, RoutedEventArgs e)
    {
        Topmost = !Topmost;
        SaveState();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) { Hide(); }

    private void Maximize_Click(object sender, RoutedEventArgs e) { ToggleMaximize(); }
}
```

3. XÓA file ViewModels/PageViewModel.cs (không còn nơi nào dùng sau khi MainWindow.xaml đã được ghi đè). Trước khi xóa, tìm trong các file .cs và .xaml (bỏ bin/obj) xem còn tham chiếu `PageViewModel` không; nếu còn ở file KHÁC hai file trên thì DỪNG và báo vị trí, không xóa.

4. `dotnet build` phải 0 error. Nếu lỗi do Views/SettingsWindow.xaml.cs hoặc SettingsViewModel (chưa sửa ở bước này), vẫn báo nguyên văn lỗi và DỪNG.

Xong thì trả lời đúng một dòng: "Bước 0032-14 đã xong giờ đợi prompt bước 0032-15".
````

## Bước 0032-15 — SettingsViewModel có Hướng và Chia đôi

````
Bước 0032-15 — SettingsViewModel thêm Hướng màn hình và Chia đôi

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: ViewModels/SettingsViewModel.cs

Bối cảnh: thêm 2 mục vào cùng cơ chế "xem trước + Lưu/Không lưu" đang có (màu nền, độ trong suốt). Hướng và Chia đôi xem trước qua LayoutViewModel.Preview(...), lưu qua LayoutViewModel.Commit(...). "Đặt lại mặc định" đưa cả 4 mục về mặc định (nền #1E1E2E, 100%, Dọc, không chia đôi).

Việc cần làm: GHI ĐÈ TOÀN BỘ ViewModels/SettingsViewModel.cs bằng:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Core;
using MiniDashboard.Helpers;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IThemeService _theme;
    private readonly LayoutViewModel _layout;
    private bool _suspend;

    public SettingsViewModel(IThemeService theme, LayoutViewModel layout)
    {
        _theme = theme;
        _layout = layout;
        LoadFromSaved();
    }

    public IReadOnlyList<ColorPreset> Presets => ThemePresets.All;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OpacityText))]
    private double _opacityPercent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ColorText))]
    private string _pendingHex = ThemePresets.DefaultHex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ColorText))]
    private ColorPreset? _selectedPreset;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPortrait))]
    [NotifyPropertyChangedFor(nameof(SplitHint))]
    private bool _isLandscape;

    [ObservableProperty]
    private bool _isSplit;

    [ObservableProperty]
    private bool _isDirty;

    public bool IsPortrait
    {
        get => !IsLandscape;
        set { if (value) IsLandscape = false; }   // chỉ xử lý khi được chọn
    }

    public string OpacityText => $"{OpacityInt}%";

    public string ColorText => SelectedPreset is { } p
        ? $"{p.Name} ({p.Hex})"
        : $"Màu hiện tại ({PendingHex})";

    public string OrientationHint
    {
        get
        {
            var (pw, ph) = LayoutMetrics.MinSize(DisplayOrientation.Portrait);
            var (lw, lh) = LayoutMetrics.MinSize(DisplayOrientation.Landscape);
            return $"Quy định kích thước tối thiểu khi kéo góc dưới cửa sổ: Dọc {pw}×{ph}, Ngang {lw}×{lh}.";
        }
    }

    public string SplitHint => IsLandscape
        ? "Hướng Ngang: chia Trái / Phải. Kéo thanh ngăn để đổi kích thước hai phần; chọn widget ở ô danh sách góc dưới trái mỗi phần."
        : "Hướng Dọc: chia Trên / Dưới. Kéo thanh ngăn để đổi kích thước hai phần; chọn widget ở ô danh sách góc dưới trái mỗi phần.";

    private int OpacityInt => (int)Math.Round(OpacityPercent);

    private DisplayOrientation PendingOrientation =>
        IsLandscape ? DisplayOrientation.Landscape : DisplayOrientation.Portrait;

    partial void OnOpacityPercentChanged(double value) => OnPendingChanged();

    partial void OnPendingHexChanged(string value) => OnPendingChanged();

    partial void OnIsLandscapeChanged(bool value) => OnPendingChanged();

    partial void OnIsSplitChanged(bool value) => OnPendingChanged();

    partial void OnSelectedPresetChanged(ColorPreset? value)
    {
        if (_suspend || value is null) return;
        PendingHex = value.Hex;
    }

    private void OnPendingChanged()
    {
        if (_suspend) return;

        _theme.Apply(PendingHex, OpacityInt);                  // xem trước màu/độ trong suốt
        _layout.Preview(PendingOrientation, IsSplit);          // xem trước hướng/chia đôi

        IsDirty = !ColorMath.SameHex(PendingHex, _theme.Saved.BgHex)
                  || OpacityInt != _theme.Saved.OpacityPercent
                  || PendingOrientation != _layout.Saved.Orientation
                  || IsSplit != _layout.Saved.IsSplit;
    }

    private void LoadFromSaved()
    {
        _suspend = true;
        OpacityPercent = _theme.Saved.OpacityPercent;
        PendingHex = _theme.Saved.BgHex;
        SelectedPreset = ThemePresets.All.FirstOrDefault(p => ColorMath.SameHex(p.Hex, PendingHex));
        IsLandscape = _layout.Saved.Orientation == DisplayOrientation.Landscape;
        IsSplit = _layout.Saved.IsSplit;
        _suspend = false;
        IsDirty = false;
    }

    [RelayCommand]
    private void Save()
    {
        _theme.Save(PendingHex, OpacityInt);
        _layout.Commit(PendingOrientation, IsSplit);
        IsDirty = false;
    }

    [RelayCommand]
    private void Revert()
    {
        LoadFromSaved();
        _theme.Apply(_theme.Saved.BgHex, _theme.Saved.OpacityPercent);
        _layout.Preview(_layout.Saved.Orientation, _layout.Saved.IsSplit);
    }

    [RelayCommand]
    private void ResetDefault()
    {
        OpacityPercent = ThemePresets.DefaultOpacity;
        PendingHex = ThemePresets.DefaultHex;
        SelectedPreset = ThemePresets.All.FirstOrDefault(p => ColorMath.SameHex(p.Hex, ThemePresets.DefaultHex));
        IsLandscape = false;
        IsSplit = false;
    }
}
```

Xong thì trả lời đúng một dòng: "Bước 0032-15 đã xong giờ đợi prompt bước 0032-16".
````

## Bước 0032-16 — Cửa sổ Cài đặt có Hướng và Chia đôi

````
Bước 0032-16 — SettingsWindow thêm mục Hướng màn hình và Chia đôi cửa sổ

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Views/SettingsWindow.xaml, Views/SettingsWindow.xaml.cs

Bối cảnh: thêm 2 mục dưới phần chọn màu; cửa sổ cao hơn (620) và nội dung nằm trong ScrollViewer, hàng nút Lưu/Không lưu cố định ở dưới. Khi cửa sổ chính đổi kích thước (do đổi hướng), cửa sổ Cài đặt tự dời để vẫn nằm cạnh. Không đặt GroupName cho hai RadioButton (chúng cùng nằm trong một StackPanel nên tự thành một nhóm; GroupName làm hỏng binding hai chiều).

Việc cần làm:
1. GHI ĐÈ TOÀN BỘ Views/SettingsWindow.xaml:

```xml
<Window x:Class="MiniDashboard.Views.SettingsWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Cài đặt" Width="340" Height="620"
        ResizeMode="NoResize" ShowInTaskbar="False"
        WindowStartupLocation="Manual"
        Background="{DynamicResource SolidBgBrush}"
        Foreground="{DynamicResource TextBrush}">
  <Window.Resources>
    <BooleanToVisibilityConverter x:Key="BoolToVis"/>

    <Style x:Key="SwatchItem" TargetType="ListBoxItem">
      <Setter Property="Margin" Value="4"/>
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="ToolTip" Value="{Binding Name}"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="ListBoxItem">
            <Grid Width="36" Height="36">
              <Ellipse x:Name="Ring" Stroke="Transparent" StrokeThickness="2"/>
              <Ellipse Margin="4" Fill="{Binding Hex}"
                       Stroke="{DynamicResource BorderBrush}" StrokeThickness="1"/>
            </Grid>
            <ControlTemplate.Triggers>
              <Trigger Property="IsMouseOver" Value="True">
                <Setter TargetName="Ring" Property="Stroke" Value="{DynamicResource MutedBrush}"/>
              </Trigger>
              <Trigger Property="IsSelected" Value="True">
                <Setter TargetName="Ring" Property="Stroke" Value="{DynamicResource AccentBrush}"/>
              </Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key="PrimaryBtn" TargetType="Button">
      <Setter Property="Foreground" Value="White"/>
      <Setter Property="Background" Value="{DynamicResource AccentBrush}"/>
      <Setter Property="Padding" Value="16,6"/>
      <Setter Property="Margin" Value="8,0,0,0"/>
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="Button">
            <Border Background="{TemplateBinding Background}" CornerRadius="6"
                    Padding="{TemplateBinding Padding}">
              <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
            </Border>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>

    <Style x:Key="GhostBtn" TargetType="Button">
      <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
      <Setter Property="Background" Value="Transparent"/>
      <Setter Property="Padding" Value="12,6"/>
      <Setter Property="Cursor" Value="Hand"/>
      <Setter Property="Template">
        <Setter.Value>
          <ControlTemplate TargetType="Button">
            <Border Background="{TemplateBinding Background}" BorderBrush="{DynamicResource BorderBrush}"
                    BorderThickness="1" CornerRadius="6" Padding="{TemplateBinding Padding}">
              <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
            </Border>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Window.Resources>

  <Grid Margin="16">
    <Grid.RowDefinitions>
      <RowDefinition Height="*"/>
      <RowDefinition Height="Auto"/>
    </Grid.RowDefinitions>

    <ScrollViewer Grid.Row="0" VerticalScrollBarVisibility="Auto" Padding="0,0,8,0">
      <StackPanel>

        <TextBlock Text="Độ trong suốt" FontWeight="SemiBold"/>
        <DockPanel Margin="0,8,0,0">
          <TextBlock DockPanel.Dock="Right" Width="44" TextAlignment="Right" VerticalAlignment="Center"
                     Text="{Binding OpacityText}" Foreground="{DynamicResource MutedBrush}"/>
          <Slider Minimum="20" Maximum="100" TickFrequency="5" IsSnapToTickEnabled="True"
                  Value="{Binding OpacityPercent, Mode=TwoWay}"/>
        </DockPanel>
        <TextBlock Text="Áp dụng cho nền cửa sổ và các khối; thanh tiêu đề luôn đặc."
                   FontSize="11" TextWrapping="Wrap" Margin="0,4,0,0"
                   Foreground="{DynamicResource MutedBrush}"/>

        <TextBlock Text="Màu nền cửa sổ" FontWeight="SemiBold" Margin="0,20,0,0"/>
        <ListBox Margin="-4,8,0,0" ItemsSource="{Binding Presets}"
                 SelectedItem="{Binding SelectedPreset, Mode=TwoWay}"
                 ItemContainerStyle="{StaticResource SwatchItem}"
                 Background="Transparent" BorderThickness="0"
                 ScrollViewer.HorizontalScrollBarVisibility="Disabled"
                 ScrollViewer.VerticalScrollBarVisibility="Disabled">
          <ListBox.ItemsPanel>
            <ItemsPanelTemplate>
              <UniformGrid Columns="6"/>
            </ItemsPanelTemplate>
          </ListBox.ItemsPanel>
        </ListBox>
        <TextBlock Text="{Binding ColorText}" FontSize="12" Margin="0,8,0,0"
                   Foreground="{DynamicResource MutedBrush}"/>

        <TextBlock Text="Hướng màn hình" FontWeight="SemiBold" Margin="0,20,0,0"/>
        <StackPanel Orientation="Horizontal" Margin="0,8,0,0">
          <RadioButton Content="Dọc" Margin="0,0,28,0"
                       Foreground="{DynamicResource TextBrush}"
                       IsChecked="{Binding IsPortrait, Mode=TwoWay}"/>
          <RadioButton Content="Ngang"
                       Foreground="{DynamicResource TextBrush}"
                       IsChecked="{Binding IsLandscape, Mode=TwoWay}"/>
        </StackPanel>
        <TextBlock Text="{Binding OrientationHint}" FontSize="11" TextWrapping="Wrap" Margin="0,4,0,0"
                   Foreground="{DynamicResource MutedBrush}"/>

        <TextBlock Text="Chia đôi cửa sổ" FontWeight="SemiBold" Margin="0,20,0,0"/>
        <CheckBox Content="Chia cửa sổ làm hai phần" Margin="0,8,0,0"
                  Foreground="{DynamicResource TextBrush}"
                  IsChecked="{Binding IsSplit, Mode=TwoWay}"/>
        <TextBlock Text="{Binding SplitHint}" FontSize="11" TextWrapping="Wrap" Margin="0,4,0,0"
                   Foreground="{DynamicResource MutedBrush}"/>

      </StackPanel>
    </ScrollViewer>

    <Grid Grid.Row="1" Margin="0,12,0,0">
      <Button Content="Đặt lại mặc định" HorizontalAlignment="Left"
              Style="{StaticResource GhostBtn}" Command="{Binding ResetDefaultCommand}"/>
      <StackPanel Orientation="Horizontal" HorizontalAlignment="Right"
                  Visibility="{Binding IsDirty, Converter={StaticResource BoolToVis}}">
        <Button Content="Không lưu" Style="{StaticResource GhostBtn}" Command="{Binding RevertCommand}"/>
        <Button Content="Lưu" Style="{StaticResource PrimaryBtn}" Command="{Binding SaveCommand}"/>
      </StackPanel>
    </Grid>
  </Grid>
</Window>
```

2. GHI ĐÈ TOÀN BỘ Views/SettingsWindow.xaml.cs:

```csharp
using System.ComponentModel;
using System.Windows;
using MiniDashboard.Helpers;
using MiniDashboard.ViewModels;

namespace MiniDashboard.Views;

public partial class SettingsWindow : Window
{
    private Window? _owner;

    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        Loaded += (_, _) =>
        {
            _owner = Owner;
            if (_owner != null) _owner.SizeChanged += OwnerSizeChanged;
        };
        Closed += (_, _) =>
        {
            if (_owner != null) _owner.SizeChanged -= OwnerSizeChanged;
        };
    }

    // Cửa sổ chính đổi kích thước (vd đổi hướng) thì dời Cài đặt để vẫn nằm cạnh.
    private void OwnerSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_owner != null) WindowPlacement.PlaceBeside(this, _owner);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Đóng cửa sổ khi chưa bấm Lưu = Không lưu: trả về cài đặt cũ.
        if (DataContext is SettingsViewModel { IsDirty: true } vm)
            vm.RevertCommand.Execute(null);

        base.OnClosing(e);
    }
}
```

3. Chạy `dotnet build` (0 error), rồi báo ngắn gọn (không quá 10 dòng): danh sách file đã tạo/đổi/xóa trong giai đoạn 1c, và xác nhận không còn tham chiếu `PageViewModel`, `SelectedPage`, `TabListBox` trong Views/ và ViewModels/.

Xong thì trả lời thêm đúng một dòng: "Bước 0032-16 đã xong giờ đợi prompt bước 0033".
````

---

## Khi nào nên chạy thử

| Sau bước | Chạy? | Xem gì |
|---|---|---|
| 0032-10 | Không | Cửa sổ tạm trống nội dung, bình thường |
| **0032-14** | **Bắt buộc** | Không còn tab; một khối hiện đồng hồ; góc dưới trái có ComboBox "🕒 Đồng hồ". Mở danh sách (xổ lên trên), chọn lại được. Kéo góc dưới phải: đồng hồ phóng/thu theo khối; cửa sổ không nhỏ hơn 320×420 |
| **0032-16** | **Bắt buộc** | Danh sách kiểm tra bên dưới |

## Kiểm tra bằng tay sau Bước 0032-16

1. Bấm ⚙: thấy mục **Hướng màn hình** (Dọc/Ngang) và **Chia đôi cửa sổ**.
2. Chọn **Ngang**: cửa sổ chính tự thành dạng ngang (khoảng 540×360); hiện Lưu / Không lưu; cửa sổ Cài đặt dời theo để vẫn nằm cạnh. Bấm **Không lưu**: cửa sổ về lại dọc 360×540.
3. Chọn **Ngang**, bấm **Lưu**, đóng Cài đặt, thử kéo góc dưới phải co nhỏ: dừng ở **480×300**. Đổi lại **Dọc**, Lưu: dừng ở **320×420**.
4. Bật **Chia cửa sổ làm hai phần**: hướng Ngang thì chia **Trái/Phải**, hướng Dọc thì chia **Trên/Dưới**. Mỗi phần có ComboBox riêng ở góc dưới trái (hiện cả hai phần đều là Đồng hồ vì mới có một widget).
5. Kéo **thanh ngăn** giữa hai phần: hai phần đổi kích thước, đồng hồ trong mỗi phần phóng/thu theo phần của nó; thanh ngăn dừng ở khoảng 20–80% và không làm phần nào nhỏ hơn mức tối thiểu.
6. Thoát hẳn app (tray → Thoát), mở lại: giữ nguyên hướng, chia đôi, vị trí thanh ngăn và widget của mỗi phần.
7. Mở lại Cài đặt, đổi vài thứ rồi đóng bằng ✕ mà không Lưu: mọi thứ trở về như cũ.
8. Bấm **Đặt lại mặc định**: nền `#1E1E2E`, 100%, hướng Dọc, không chia đôi.
9. Phóng to cửa sổ khi đang chia đôi: bố cục tràn màn hình, TitleBar vẫn tự ẩn và hiện khi rê chuột mép trên.

Nếu đạt: `git add -A` rồi `git commit -m "Phase 1c: huong doc/ngang, chia doi, combobox chon widget"`.

Lưu ý:

- Khi thêm widget mới ở giai đoạn sau, mỗi widget cần khai báo `DesignWidth/DesignHeight` (nếu không sẽ dùng mặc định 300×200) và có DataTemplate trong `Resources/WidgetTemplates.xaml`; nó sẽ tự xuất hiện trong ComboBox.
- Bảng `Pages` và `WidgetInstances` trong DB không còn được dùng; sẽ dọn bằng một migration ở giai đoạn sau.
