# Giai đoạn 1b — Cài đặt giao diện nền (Bước 0032-2 đến 0032-7)

Làm SAU giai đoạn 1 (và bước sửa lệch 0032-1), TRƯỚC khi làm widget.

Kết quả cuối giai đoạn:

- Nút ⚙ mở cửa sổ Cài đặt nằm **cạnh** cửa sổ chính (để nhìn thấy xem trước).
- **Độ trong suốt**: thanh trượt 20–100%, bước 5%.
- **Màu nền**: 24 màu định sẵn, chọn một màu.
- Kéo/chọn là cửa sổ chính đổi **ngay** (xem trước). Nếu khác giá trị đã lưu thì hiện **Lưu / Không lưu**. Lưu thì ghi vào DB (bảng `AppSettings`), Không lưu thì trả về cài đặt cũ.

## Các quyết định thiết kế (để bạn biết trước)

| Vấn đề | Cách làm |
|---|---|
| Chữ có đọc được khi nền trắng? | Màu chữ **tự đổi** sáng/tối theo độ sáng của màu nền (chuẩn tương phản WCAG). Màu "khối" (card widget), viền, TitleBar cũng được tính từ màu nền. |
| TitleBar | Luôn **đặc** (không trong suốt), màu lấy từ nền nhạt/đậm hơn 8%. |
| Các khối widget (card) | Trong suốt **theo thanh trượt** cùng với nền. Chữ và icon luôn đặc. |
| Độ trong suốt tối thiểu | 20%, để cửa sổ không biến mất. |
| Đóng cửa sổ Cài đặt khi chưa Lưu | Coi như **Không lưu** (tự trả về cài đặt cũ). |
| Màu mặc định hiện tại `#1E1E2E` không nằm trong 24 màu | Thêm nút **Đặt lại mặc định** để quay về giao diện cũ (nền `#1E1E2E`, 100%). |
| Lưu ở đâu | Bảng `AppSettings`: khóa `ui.bg.color` (vd `#FFFFFF`) và `ui.bg.opacity` (số nguyên 20–100). |

Cách dùng giống các giai đoạn trước: mỗi bước một task mới trong Kilo, dán nguyên khối, chờ dòng "đã xong", rồi commit.

---

## Bước 0032-2 — Bảng màu, hàm tính màu

````
Bước 0032-2 — Bảng 24 màu và hàm tính màu

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Services/ThemePresets.cs, Helpers/ColorMath.cs (tạo mới)

Việc cần làm:
1. Tạo Services/ThemePresets.cs:

```csharp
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
```

2. Tạo Helpers/ColorMath.cs:

```csharp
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
```

Xong thì trả lời đúng một dòng: "Bước 0032-2 đã xong giờ đợi prompt bước 0032-3".
````

## Bước 0032-3 — ThemeService (áp dụng và lưu)

````
Bước 0032-3 — ThemeService

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Services/ThemeService.cs (tạo mới)

Bối cảnh: ThemeService đổi các brush trong Application.Current.Resources lúc chạy (cửa sổ dùng {DynamicResource} nên tự cập nhật), và lưu/đọc cài đặt trong bảng AppSettings (model AppSetting: Key, Value, UpdatedAtUtc).

Việc cần làm: tạo Services/ThemeService.cs:

```csharp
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
```

Chưa đăng ký DI ở bước này (bước 0032-4).

Xong thì trả lời đúng một dòng: "Bước 0032-3 đã xong giờ đợi prompt bước 0032-4".
````

## Bước 0032-4 — Nối theme vào app

````
Bước 0032-4 — Nối theme vào app: brush mới, DI, nạp lúc khởi động

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Themes/DarkTheme.xaml, Views/MainWindow.xaml, App.xaml.cs

Việc cần làm:
1. Themes/DarkTheme.xaml: thêm 2 dòng sau vào TRƯỚC thẻ đóng </ResourceDictionary> (giữ nguyên mọi thứ khác):

```xml
  <SolidColorBrush x:Key="HeaderBrush" Color="#2A2A3C"/>
  <SolidColorBrush x:Key="SolidBgBrush" Color="#1E1E2E"/>
```

2. Views/MainWindow.xaml: trên Border x:Name="Header", đổi `Background="{DynamicResource SurfaceBrush}"` thành `Background="{DynamicResource HeaderBrush}"`. KHÔNG đổi chỗ nào khác (các khối widget trong DataTemplate vẫn dùng SurfaceBrush).

3. App.xaml.cs:
   a. Thêm dòng đăng ký vào ServiceCollection, trước `Services = sc.BuildServiceProvider();`:
      `sc.AddSingleton<IThemeService, ThemeService>();`
   b. Ngay SAU dòng `DbInitializer.Initialize(...)` và TRƯỚC dòng tạo MainWindow (`GetRequiredService<Views.MainWindow>()`), thêm:
      `Services.GetRequiredService<IThemeService>().Load();`

Xong thì trả lời đúng một dòng: "Bước 0032-4 đã xong giờ đợi prompt bước 0032-5".
````

## Bước 0032-5 — SettingsViewModel

````
Bước 0032-5 — SettingsViewModel

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: ViewModels/SettingsViewModel.cs (tạo mới), App.xaml.cs

Việc cần làm:
1. Tạo ViewModels/SettingsViewModel.cs:

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Helpers;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IThemeService _theme;
    private bool _suspend;

    public SettingsViewModel(IThemeService theme)
    {
        _theme = theme;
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
    private bool _isDirty;

    public string OpacityText => $"{OpacityInt}%";

    public string ColorText => SelectedPreset is { } p
        ? $"{p.Name} ({p.Hex})"
        : $"Màu hiện tại ({PendingHex})";

    private int OpacityInt => (int)Math.Round(OpacityPercent);

    partial void OnOpacityPercentChanged(double value) => OnPendingChanged();

    partial void OnPendingHexChanged(string value) => OnPendingChanged();

    partial void OnSelectedPresetChanged(ColorPreset? value)
    {
        if (_suspend || value is null) return;
        PendingHex = value.Hex;
    }

    private void OnPendingChanged()
    {
        if (_suspend) return;
        _theme.Apply(PendingHex, OpacityInt);   // xem trước ngay
        IsDirty = !ColorMath.SameHex(PendingHex, _theme.Saved.BgHex)
                  || OpacityInt != _theme.Saved.OpacityPercent;
    }

    private void LoadFromSaved()
    {
        _suspend = true;
        OpacityPercent = _theme.Saved.OpacityPercent;
        PendingHex = _theme.Saved.BgHex;
        SelectedPreset = ThemePresets.All.FirstOrDefault(p => ColorMath.SameHex(p.Hex, PendingHex));
        _suspend = false;
        IsDirty = false;
    }

    [RelayCommand]
    private void Save()
    {
        _theme.Save(PendingHex, OpacityInt);
        IsDirty = false;
    }

    [RelayCommand]
    private void Revert()
    {
        LoadFromSaved();
        _theme.Apply(_theme.Saved.BgHex, _theme.Saved.OpacityPercent);
    }

    [RelayCommand]
    private void ResetDefault()
    {
        OpacityPercent = ThemePresets.DefaultOpacity;
        PendingHex = ThemePresets.DefaultHex;
        SelectedPreset = ThemePresets.All.FirstOrDefault(p => ColorMath.SameHex(p.Hex, ThemePresets.DefaultHex));
    }
}
```

2. App.xaml.cs: thêm vào ServiceCollection, trước `Services = sc.BuildServiceProvider();`:
   `sc.AddTransient<SettingsViewModel>();`
   (using MiniDashboard.ViewModels đã có sẵn trong file này.)

Xong thì trả lời đúng một dòng: "Bước 0032-5 đã xong giờ đợi prompt bước 0032-6".
````

## Bước 0032-6 — Giao diện cửa sổ Cài đặt

````
Bước 0032-6 — Giao diện cửa sổ Cài đặt và nối nút ⚙

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Views/SettingsWindow.xaml, Views/SettingsWindow.xaml.cs, Views/MainWindow.xaml.cs

Việc cần làm:
1. GHI ĐÈ TOÀN BỘ Views/SettingsWindow.xaml bằng nội dung sau. Ghi chú: thứ tự thuộc tính Minimum, Maximum PHẢI đứng TRƯỚC Value trên Slider (nếu đảo, giá trị bị cắt về 10). Màu White trên nút Lưu là ngoại lệ có chủ ý (chữ trắng trên màu nhấn).

```xml
<Window x:Class="MiniDashboard.Views.SettingsWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Cài đặt" Width="340" Height="500"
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
      <RowDefinition Height="Auto"/>
      <RowDefinition Height="Auto"/>
      <RowDefinition Height="*"/>
      <RowDefinition Height="Auto"/>
    </Grid.RowDefinitions>

    <StackPanel Grid.Row="0">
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
    </StackPanel>

    <StackPanel Grid.Row="1" Margin="0,20,0,0">
      <TextBlock Text="Màu nền cửa sổ" FontWeight="SemiBold"/>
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
    </StackPanel>

    <Grid Grid.Row="3">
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
using MiniDashboard.ViewModels;

namespace MiniDashboard.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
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

3. Views/MainWindow.xaml.cs: thêm `using Microsoft.Extensions.DependencyInjection;` ở đầu file (nếu chưa có), và THAY thân method Settings_Click bằng:

```csharp
        var vm = App.Services.GetRequiredService<SettingsViewModel>();
        var win = new SettingsWindow(vm) { Owner = this };
        win.ShowDialog();
```

Không sửa phần khác của MainWindow.xaml.cs.

Xong thì trả lời đúng một dòng: "Bước 0032-6 đã xong giờ đợi prompt bước 0032-7".
````

## Bước 0032-7 — Đặt cửa sổ Cài đặt cạnh cửa sổ chính

````
Bước 0032-7 — Đặt cửa sổ Cài đặt cạnh cửa sổ chính

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Helpers/WindowPlacement.cs (tạo mới), Views/MainWindow.xaml.cs

Bối cảnh: cửa sổ Cài đặt (340x500) nếu mở giữa màn hình sẽ che cửa sổ chính (360x540) nên không xem trước được. Cần đặt nó nằm CẠNH cửa sổ chính, trong vùng làm việc của đúng màn hình mà cửa sổ chính đang ở (kể cả màn hình phụ).

Việc cần làm:
1. Tạo Helpers/WindowPlacement.cs:

```csharp
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MiniDashboard.Helpers;

public static class WindowPlacement
{
    private const int MONITOR_DEFAULTTONEAREST = 2;

    /// <summary>Đặt child nằm bên phải owner; không đủ chỗ thì bên trái; vẫn không đủ thì sát mép phải màn hình.</summary>
    public static void PlaceBeside(Window child, Window owner, double gap = 8)
    {
        Rect work = GetWorkAreaDip(owner);

        double cw = child.Width;
        double ch = Math.Min(child.Height, work.Height);
        child.Height = ch;

        Rect o = owner.WindowState == WindowState.Maximized
            ? work
            : new Rect(owner.Left, owner.Top, owner.ActualWidth, owner.ActualHeight);

        double left = o.Right + gap;
        if (left + cw > work.Right) left = o.Left - cw - gap;
        if (left < work.Left) left = Math.Max(work.Left, work.Right - cw);

        double top = Math.Clamp(o.Top, work.Top, Math.Max(work.Top, work.Bottom - ch));

        child.WindowStartupLocation = WindowStartupLocation.Manual;
        child.Left = left;
        child.Top = top;
    }

    private static Rect GetWorkAreaDip(Window owner)
    {
        var hwnd = new WindowInteropHelper(owner).Handle;
        if (hwnd != IntPtr.Zero)
        {
            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
            {
                var source = PresentationSource.FromVisual(owner);
                var m = source?.CompositionTarget?.TransformFromDevice ?? System.Windows.Media.Matrix.Identity;
                var tl = m.Transform(new Point(info.rcWork.left, info.rcWork.top));
                var br = m.Transform(new Point(info.rcWork.right, info.rcWork.bottom));
                return new Rect(tl, br);
            }
        }
        return SystemParameters.WorkArea;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int left; public int top; public int right; public int bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public int dwFlags;
    }
}
```

2. Views/MainWindow.xaml.cs: trong Settings_Click, ngay SAU dòng tạo `win` và TRƯỚC `win.ShowDialog();`, thêm: `WindowPlacement.PlaceBeside(win, this);`

3. Chạy `dotnet build` (0 error), rồi báo ngắn gọn (không quá 8 dòng): các file đã tạo/đổi trong giai đoạn 1b (Services/ThemePresets.cs, Services/ThemeService.cs, Helpers/ColorMath.cs, Helpers/WindowPlacement.cs, ViewModels/SettingsViewModel.cs, Views/SettingsWindow.xaml(.cs), Themes/DarkTheme.xaml, Views/MainWindow.xaml(.cs), App.xaml.cs).

Xong thì trả lời thêm đúng một dòng: "Bước 0032-7 đã xong giờ đợi prompt bước 0033".
````

---

## Khi nào nên chạy thử

| Sau bước | Chạy? | Xem gì |
|---|---|---|
| 0032-4 | Nên | App vẫn khởi động, giao diện **giống hệt trước** (nền, TitleBar, thẻ widget). Đây là lần đầu `ThemeService.Load()` chạy |
| 0032-6 | **Bắt buộc** | Cửa sổ Cài đặt hoạt động: kéo thanh trượt, chọn màu, Lưu / Không lưu. Cửa sổ Cài đặt lúc này có thể đè lên cửa sổ chính (sẽ sửa ở 0032-7) |
| 0032-7 | **Bắt buộc** | Danh sách kiểm tra bên dưới |

## Kiểm tra bằng tay sau Bước 0032-7

1. Bấm ⚙: cửa sổ Cài đặt nằm **cạnh** cửa sổ chính (bên phải, hoặc bên trái nếu hết chỗ), không che nó. Thử cả trên màn hình phụ.
2. Kéo thanh trượt xuống: nền cửa sổ trong suốt dần, thấy được màn hình phía sau. **TitleBar vẫn đặc**, chữ và đồng hồ vẫn rõ. Khi mức khác mức đã lưu thì hiện **Không lưu / Lưu**.
3. Chọn "Trắng tinh": nền trắng, chữ tự đổi sang màu tối, các tab và đồng hồ vẫn đọc được. Quanh màu đang chọn có vòng tím; rê chuột lên màu thì thấy tên (tooltip).
4. Bấm **Không lưu**: trở về đúng màu và độ trong suốt cũ, hai nút biến mất.
5. Chọn một màu và một độ trong suốt, bấm **Lưu**: hai nút biến mất. Đóng Cài đặt, thoát app hẳn (tray → Thoát), mở lại: màu và độ trong suốt được giữ nguyên.
6. Đổi vài thứ rồi đóng cửa sổ Cài đặt bằng nút ✕ mà không Lưu: cửa sổ chính trở lại như cũ.
7. Bấm **Đặt lại mặc định**: nền `#1E1E2E`, 100% (nếu khác mức đã lưu thì hiện Lưu / Không lưu).
8. Phóng to cửa sổ chính khi đang trong suốt: vẫn hoạt động đúng; mở Cài đặt lúc đang phóng to thì cửa sổ Cài đặt nằm sát mép phải màn hình.

Nếu đạt: `git add -A` rồi `git commit -m "Phase 1b: cai dat mau nen va do trong suot"`.

Lưu ý: cửa sổ Cài đặt tạm thời dùng khung tiêu đề mặc định của Windows (thanh tiêu đề sáng). Có thể tự vẽ lại cho đồng bộ ở một bước sau.
