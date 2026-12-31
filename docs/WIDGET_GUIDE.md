# WIDGET_GUIDE: quy tắc tạo widget cho Mini Dashboard

Cập nhật 24/12/2026, khớp code hiện tại (GmailInbox, SysMonitor, Weather, Clock, KoiPond, YouTubeAudio). Đọc kèm `CONTEXT.md` (ngữ cảnh ngắn) và `ARCHITECTURE.md` (thiết kế). Tài liệu này là luật cho mọi widget mới; người và AI (Kilo) đều phải tuân theo.

## 1. Mô hình hiện tại

- Dashboard chỉ có bố cục **Board** (`MasonryPanel`/`WidgetCardView`/`BoardViewModel`). Pane đã tắt.
- Mọi widget có thể được đưa **ra desktop** thành cửa sổ riêng, thường ở chế độ Liquid Glass. **Widget phải chạy đúng trên cả Board và Desktop.**
- Mỗi instance có settings riêng (`Instance.SettingsJson`).
- **Widget phải dùng được ở khoảng 220×180.** Trên desktop, viền kính còn lấy thêm 10 đến 30 mỗi phía.

## 2. Checklist ngắn (mọi widget mới)

1. Nằm trong `Widgets/<Tên>/`, namespace `MiniDashboard.Widgets.<Tên>`.
2. View chạy **FillPane**: có `ctl:PaneHints.FillPane="True"` **và** ViewModel implement `IFillPaneWidget`. Không `Width`/`Height` cứng, chỉ `MinWidth`/`MinHeight`.
3. Khung ngoài là `<Border>` định nghĩa `Border.Style` inline (xem mẫu mục 6), **không** dùng `{DynamicResource WidgetCard}` trực tiếp vì trigger `IsInCard` của các widget thực tế phải đặt đủ `Padding="0"` (lỗi thiếu Padding đã gặp ở SysMonitor/Weather).
4. Chỉ `{DynamicResource}` cho màu, kể cả chữ. Không hard-code, không `StaticResource` cho brush, không tự vẽ nền đặc (mục 6b).
5. Không dùng Button/ComboBox/ScrollBar mặc định của Windows. Dùng style `Widget*` (mục 8).
6. Constructor ViewModel không có hiệu ứng phụ: không gọi mạng, không `Settings.Set`, không bật timer.
7. Chỉ làm việc khi đang hiện (`OnShown`/`OnHidden`). Widget ở desktop luôn được coi là đang hiện.
8. Mạng: có timeout, có huỷ, có thời gian chờ sau lỗi. Không thử lại mỗi giây.
9. Dữ liệu người dùng đã lưu có thể lỗi thời: không `First()` trên danh sách, luôn có đường lùi (mẫu `WeatherCities.Resolve`).
10. Không logic nghiệp vụ trong code-behind (chỉ xử lý giao diện thuần).
11. Nội dung cuộn được khi ô thấp (`ScrollViewer`), không bị cắt cụt.
12. Qua danh sách kiểm thử ở mục 13 trước khi coi là xong.

## 3. Cấu trúc file

```
Widgets/<Tên>/
  <Tên>Definition.cs    IWidgetDefinition, đăng ký các input cài đặt (mục 4b)
  <Tên>ViewModel.cs     WidgetViewModelBase (+ IFillPaneWidget)
  <Tên>View.xaml(.cs)   UserControl, FillPane
  <Tên>Models.cs        DTO và item hiển thị (nếu cần)
```

### Definition mẫu (theo WeatherDefinition / GmailInboxDefinition / SysMonitorDefinition)

```csharp
using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Foo;

public sealed class FooDefinition : IWidgetDefinition
{
    public string Key => "foo";                    // duy nhất, chữ thường
    public string DisplayName => "Tên hiển thị";
    public string Icon => "🧩";
    public WidgetSize DefaultSize => WidgetSize.Normal;
    public bool AllowMultiple => true;

    // Chỉ là kích thước dự phòng; widget FillPane không dùng khung thiết kế này.
    public double DesignWidth => 280;
    public double DesignHeight => 360;

    // Cỡ cửa sổ nhỏ nhất trên desktop (mặc định 220 x 140): đủ để các nút chính luôn hiện.
    public double MinDesktopWidth => 240;
    public double MinDesktopHeight => 240;

    public const string DemoText = "demotext";
    public const string DemoNumber = "demonumber";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.Text(DemoText, "Lời chào", "Xin chào"),
        WidgetInput.Number(DemoNumber, "Số lượng", 5, min: 1, max: 10),
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new FooViewModel(instance);
}
```

Ví dụ thực:
- `Weather`: `Key => "weather"`, `AllowMultiple => true`, `WidgetSize.Normal`
- `SysMonitor`: `Key => "sysmon"`, `AllowMultiple => false`, `WidgetSize.Normal`
- `GmailInbox`: `Key => "gmail_inbox"`, `AllowMultiple => false`, `WidgetSize.Tall`

### Hai chỗ phải thêm dòng khi tạo widget mới

1. **`App.xaml.cs`**: `using MiniDashboard.Widgets.Foo;` + `sc.AddSingleton<IWidgetDefinition, FooDefinition>();` (gộp vào block đăng ký định nghĩa widget hiện có).
2. **`Resources/WidgetTemplates.xaml`**: khai báo namespace `xmlns:foo="clr-namespace:MiniDashboard.Widgets.Foo"` và thêm:
   ```xml
   <DataTemplate DataType="{x:Type foo:FooViewModel}">
     <foo:FooView/>
   </DataTemplate>
   ```

## 4. ViewModel và vòng đời

```csharp
using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Foo;

public sealed partial class FooViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private bool _isShown;

    public FooViewModel(WidgetInstance instance) : base(instance)
    {
        // Chỉ đọc Settings và gán FIELD (vd _selectedCity = x). Không gán property
        // (sẽ kích hoạt OnXxxChanged), không gọi mạng, không Settings.Set.
    }

    public override void OnShown()  { _isShown = true;  /* tải nếu dữ liệu cũ */ }
    public override void OnHidden() { _isShown = false; /* huỷ tác vụ, dừng timer */ }
    public override void OnTick(DateTime nowUtc)
    {
        if (!_isShown) return; // việc nhẹ, mỗi giây
    }
    protected override void OnDispose() { _isShown = false; }
}
```

Quy tắc:

- `OnTick` chạy mỗi giây cho mọi widget đang có. Phải rẻ: chỉ so sánh thời gian rồi quyết định có làm việc nặng hay không.
- Thay đổi dữ liệu từ luồng nền phải qua `Dispatcher.InvokeAsync`. Kiểm tra `CancellationToken` trước khi áp kết quả.
- Cài đặt: đăng ký và dùng theo mục 4b. Ghi khi người dùng đổi lựa chọn hoặc khi có dữ liệu mới đáng lưu, **không ghi mỗi giây**.
- Dữ liệu lưu trong settings có thể do phiên bản cũ ghi. Khi đổi danh sách lựa chọn, thêm hàm `Resolve` có đường lùi (tên cũ → tên mới → gần nhất/mặc định). Mẫu: `WeatherCities.Resolve`.
- `Dispose` huỷ `CancellationTokenSource` và bỏ đăng ký mọi sự kiện/message.

**Ngoại lệ Clipboard cho quy tắc 6 và 7**. Thẻ cần nhận cả các lần copy lúc Dashboard ở khay, kể cả trước lần `OnShown` đầu tiên. Constructor chỉ nhận phụ thuộc. `ClipboardDefinition.Create` gọi `Start()` sau khi tạo ViewModel của thẻ. Không tạo widget này ở Pane cũ hoặc khi chỉ liệt kê lựa chọn. Monitor nghe sự kiện Win32 trên luồng STA nền riêng, không hỏi vòng. `OnHidden` không dừng monitor. `OnDispose` ngắt sự kiện, yêu cầu ghi nốt và dừng có giới hạn. `OnTick` chỉ kiểm tra mốc thời gian cho hoàn tác, thông báo và đổi ngày.

## 4b. Cài đặt của widget

Widget **đăng ký** các giá trị mình dùng trong `Definition.Inputs`. Dashboard tự dựng cửa sổ cài đặt, tự lưu theo từng thẻ, tự kiểm tra giá trị. Người dùng mở bằng nút ⚙ trên thẻ, hoặc chuột phải → **Cài đặt widget** (cả trên desktop). Không ghi cứng trong code những thông số người dùng có thể muốn đổi.

```csharp
// ClockDefinition.cs
public const string TimeType = "timetype";
public const string TimeFormat = "timeformat";

public IReadOnlyList<WidgetInput> Inputs { get; } =
[
    WidgetInput.List(TimeType, "Kiểu giờ", [new("12", "12 giờ"), new("24", "24 giờ")], defaultValue: "24"),
    WidgetInput.List(TimeFormat, "Định dạng", ["hh:mm", "hh:mm:ss"], defaultValue: "hh:mm:ss"),
];
```

| Kiểu | Khai báo | Đọc | Ô nhập |
|---|---|---|---|
| Chữ | `WidgetInput.Text(name, desc, "mặc định")` | `Settings.GetText(name)` | Ô chữ |
| Số | `WidgetInput.Number(name, desc, 15, min: 5, max: 120, step: 5, unit: "phút")` | `GetNumber` / `GetInt` | Ô số, thêm thanh trượt khi có đủ min và max |
| Có/không | `WidgetInput.YesNo(name, desc, true)` | `GetBool` | Công tắc |
| Danh sách | `WidgetInput.List(name, desc, ["a", "b"])`; không ghi `defaultValue` thì lấy mục đầu tiên | `GetText` (Value của mục) | ComboBox |
| Màu | `WidgetInput.Color(name, desc, "#0E2431")` | `GetText` (`#RRGGBB`) | Ô mã màu, bảng màu nhanh, bảng màu Windows |

Mọi kiểu đều nhận thêm `hint:` (chú thích nhỏ bên dưới) và `.AsHidden()`.

Trong ViewModel:

```csharp
var minutes = Settings.GetInt(FooDefinition.Minutes);   // lấy
Settings.Set(FooDefinition.Minutes, 30);                // sửa: tự lưu, cửa sổ đang mở tự cập nhật

protected override void OnSettingChanged(string name)   // chạy khi đổi, từ cửa sổ hoặc từ Settings.Set
{
    if (name == FooDefinition.Minutes) OnPropertyChanged(nameof(MinutesText));
}
```

Quy tắc:

- Tên input viết thường, khai báo bằng `const` trong Definition và dùng lại hằng đó. Tên không phân biệt hoa thường. Đọc tên chưa đăng ký sẽ ném exception.
- Dữ liệu widget tự nhớ (vd mức vui vẻ của cá, thư đã thấy) cũng đăng ký, thêm `.AsHidden()`: không hiện trong cửa sổ và không bị "Đặt lại mặc định" xoá. Settings mất theo thẻ khi gỡ, nên nội dung người dùng tự nhập phải lưu riêng (mẫu: `NotesStore`, `PersonalDayStore`).
- Chỉ đăng ký input hiện ra khi nó có tác dụng thật.
- Giá trị trong `Get...` luôn hợp lệ: dữ liệu hỏng trả về mặc định, số bị kéo về khoảng min/max. Không cần kiểm tra lại.
- Đổi tên input hoặc cách lưu: viết `MigrateSettings` trong Definition để chuyển giá trị cũ, rồi **xoá khoá cũ** (nếu không, "Đặt lại mặc định" sẽ bị giá trị cũ ghi đè ở lần mở sau). Mẫu: `ClockDefinition`, `WeatherDefinition`.
- Thêm kiểu input mới: `WidgetInputType` + hàm tạo trong `WidgetInput`, lớp con của `WidgetInputViewModel`, `DataTemplate` trong `Views/WidgetSettingsWindow.xaml`.

## 5. Giao diện: FillPane là mặc định

Widget FillPane nhận **toàn bộ ô** ở tỉ lệ 1, nền trong suốt, không margin và không bo góc do Pane áp. Vì vậy View tự vẽ khung thẻ bằng `Border` có `Border.Style` inline (mẫu dưới) thay vì `{DynamicResource WidgetCard}`, để kiểm soát chính xác `Padding="0"` khi nằm trong Board.

### Khung chuẩn (mẫu lấy từ GmailInbox / SysMonitor / Weather)

```xml
<UserControl x:Class="MiniDashboard.Widgets.Foo.FooView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:ctl="clr-namespace:MiniDashboard.Controls"
             ctl:PaneHints.FillPane="True"
             MinWidth="220" MinHeight="180"
             Foreground="{DynamicResource TextBrush}">
  <Border>
    <Border.Style>
      <Style TargetType="Border">
        <Setter Property="Background" Value="{DynamicResource SurfaceBrush}"/>
        <Setter Property="BorderBrush" Value="{DynamicResource BorderBrush}"/>
        <Setter Property="BorderThickness" Value="1"/>
        <Setter Property="CornerRadius" Value="12"/>
        <Setter Property="Padding" Value="8"/>
        <Style.Triggers>
          <Trigger Property="ctl:WidgetHost.IsInCard" Value="True">
            <Setter Property="BorderThickness" Value="0"/>
            <Setter Property="CornerRadius" Value="0"/>
            <Setter Property="Background" Value="Transparent"/>
            <Setter Property="Margin" Value="0"/>
            <Setter Property="Padding" Value="0"/>   <!-- BẮT BUỘC, nếu không để lại khoảng trắng trong Board -->
          </Trigger>
        </Style.Triggers>
      </Style>
    </Border.Style>
    <Grid>
      <Grid.RowDefinitions>
        <RowDefinition Height="Auto"/>   <!-- tiêu đề / điều khiển -->
        <RowDefinition Height="*"/>      <!-- nội dung (ScrollViewer) -->
        <RowDefinition Height="Auto"/>   <!-- trạng thái: tải / lỗi -->
      </Grid.RowDefinitions>
      ...
    </Grid>
  </Border>
</UserControl>
```

Quy tắc bố cục:

- Phần đầu (chọn/làm mới) cố định, phần giữa cuộn dọc bằng `ScrollViewer` (`HorizontalScrollBarVisibility="Disabled"`), phần cuối là trạng thái.
- Danh sách ngang dài (vd 24 giờ) đặt trong `ScrollViewer` ngang và cho con lăn chuột cuộn ngang (mẫu: `HourlyScroll_PreviewMouseWheel` của Weather; đây là xử lý giao diện thuần nên được phép ở code-behind).
- Dùng `Grid` với cột `*`/`Auto`, `TextTrimming="CharacterEllipsis"`, `WrapPanel` cho hàng chữ phụ. Đừng giả định chiều rộng cố định.
- Widget thuần hiển thị, ít nội dung, muốn phóng to theo ô (vd đồng hồ số): bọc nội dung trong `Viewbox`. Widget nhiều nội dung và có tương tác: không dùng `Viewbox`.
- Control chỉ hiện khi rê chuột (mẫu nút 🕒 của Clock): đặt trong `Border` có `Opacity` 0 và `DataTrigger` theo `IsMouseOver` của Grid gốc (đặt `Background="Transparent"` để Grid nhận chuột), nút `Focusable="False"`.
- Chế độ không FillPane (Viewbox ở `DesignWidth × DesignHeight`) chỉ dành cho widget rất nhỏ, đơn giản. Widget mới mặc định FillPane.

## 6. Tài nguyên màu: chỉ DynamicResource

`ThemeService` thay các brush lúc chạy khi đổi theme hoặc độ trong suốt. Vì vậy mọi màu phải là `{DynamicResource ...}`.

| Key | Ý nghĩa | Dùng cho |
|---|---|---|
| `BgBrush` | Nền cửa sổ, alpha theo độ trong suốt | Mặt đồng hồ, nền sâu |
| `SurfaceBrush` | Mặt thẻ, alpha theo độ trong suốt | Thẻ widget, nền nút/ô nhập |
| `HeaderBrush` | Thanh tiêu đề, luôn đặc | Chỉ TitleBar |
| `SolidBgBrush` | Nền luôn đặc | Popup, dropdown, cửa sổ phụ |
| `AccentBrush` | Màu nhấn của theme | Số liệu chính, icon trạng thái, nút đang chọn, viền khi hover |
| `TextBrush` | Chữ chính | Nội dung, tiêu đề |
| `MutedBrush` | Chữ phụ | Chú thích, giá trị phụ |
| `BorderBrush` | Viền | Viền thẻ con, đường kẻ |
| `WarnBrush` | Cảnh báo/lỗi, cố định, không đổi theo theme | Thông báo lỗi |

Quy ước dùng màu:

- Số liệu chính và icon trạng thái: `AccentBrush`. Giá trị phụ: `MutedBrush`. Còn lại: `TextBrush`.
- Emoji hiển thị đơn sắc theo `Foreground`, nên tô được bằng `AccentBrush` (cách Weather làm: icon thời tiết và nhiệt độ chính dùng `AccentBrush`).
- `WarnBrush` được định nghĩa một lần trong `Themes/DarkTheme.xaml`, không lặp ở nơi khác.
- Trong code C#, không tạo `SolidColorBrush` cố định và không giữ tham chiếu brush lâu dài (brush bị thay object khi đổi theme). Dùng `SetResourceReference`.
- `Opacity` chỉ dùng cho hiệu ứng (hover, nhấn, tắt), không dùng để tự pha màu.

## 6b. Chạy đúng trên Desktop và Liquid Glass

Ở chế độ kính, cửa sổ desktop ghi đè cục bộ các brush: chữ trắng, `AccentBrush` được làm sáng, `SurfaceBrush` trong suốt, `BgBrush` và `BorderBrush` trắng mờ, `SolidBgBrush` tối. Widget không cần biết mình đang ở đâu, miễn là:

- Mọi màu đi qua `DynamicResource`. Màu cứng sẽ thành chữ đen chìm vào kính.
- Nền lớn dùng `SurfaceBrush` hoặc `BgBrush`. Nền đặc tự vẽ sẽ che kính (ngoại lệ có chủ ý: hồ cá KoiPond).
- Trigger `IsInCard` đầy đủ: cửa sổ desktop cũng đặt `IsInCard`.
- Không dựa vào `Unloaded` để dừng việc lâu dài (vd phát nhạc): khi chuyển Board ↔ Desktop, View được gỡ và tạo lại, **ViewModel giữ nguyên**. Trạng thái cần giữ phải nằm ở ViewModel hoặc Service.
- Trên desktop, widget FillPane nhận đúng chiều cao cửa sổ và `MinWidth`/`MinHeight` của View bị bỏ qua, nên nội dung dài phải tự cuộn bên trong. Cỡ cửa sổ nhỏ nhất khai báo bằng `MinDesktopWidth`/`MinDesktopHeight` trong Definition. Widget không FillPane được thu phóng cả khung theo `Width`/`Height` của View.
- Không giả định widget nằm trong cửa sổ chính (`Application.Current.MainWindow`).

## 7. Style và control dùng chung (Themes/PaneStyles.xaml, Themes/InputStyles.xaml)

| Style | Áp cho | Mô tả |
|---|---|---|
| `WidgetBtn` | `Button` | Nút chữ cao 24, bo 6, hover viền `AccentBrush` + lớp phủ mờ, nhấn giảm opacity, không viền focus |
| `WidgetIconBtn` | `Button` | Nút vuông 24 cho icon (↻, ✕, 🕒) |
| `WidgetComboBox` | `ComboBox` | Ô chọn gọn cao 24, dropdown nền `SolidBgBrush`, thanh cuộn mảnh |
| `WidgetComboBoxItem` | `ComboBoxItem` | Đã gắn sẵn trong `WidgetComboBox`, không cần tự gán |
| `ThinScrollBar` | `ScrollBar` | **Ngầm định cho toàn app**: thanh cuộn mảnh (vùng bấm 8px, thân thấy 5px), không cần gán |
| `WidgetTextBox`, `WidgetSlider` | `TextBox`, `Slider` | Ô nhập cao 24, thanh trượt mảnh |
| `WidgetProgress` | `ProgressBar` | Thanh phần trăm cao 6, 0 đến 100; đổi `Foreground` sang `WarnBrush` để báo mức cao |
| `WidgetToggle` | `CheckBox` | Công tắc gạt, không có chữ kèm (`InputStyles.xaml`) |
| `WidgetSwatch` | `Button` | Ô màu 20×20, màu lấy từ `Background` (`InputStyles.xaml`) |
| `WidgetGhostBtn` | `Button` | Nút trong suốt cho ô ngày, dòng danh sách: nội dung giãn hết nút, viền hiện khi rê chuột (`InputStyles.xaml`) |
| `WidgetCard` | `Border` | Khung thẻ ngoài của widget (Padding nhỏ ≤8) |
| `WidgetSectionTitle` | `TextBlock` | Tiêu đề mục: 12 SemiBold `TextBrush` |
| `WidgetCaption` | `TextBlock` | Chữ phụ: 11 `MutedBrush` |
| `ContextMenu`, `MenuItem` | menu chuột phải, menu khay | **Ngầm định cho toàn app** (`Themes/MenuStyles.xaml`), không cần gán; chưa có menu con |
| `HeaderBtn` | `Button` | **Chỉ cho TitleBar** |
| `PaneComboBox`, `PaneSplitter` | Pane | **Chỉ cho Pane** |

Cách dùng: `Style="{DynamicResource WidgetBtn}"`. Không đặt `Background`, `Foreground`, `BorderBrush`, `Height`, `FontSize` cục bộ trên control đã có style (trừ cỡ chữ của `TextBlock` dùng `WidgetCaption` khi cần).

**Cần control mới** (ToggleButton, CheckBox, Slider, TextBox, ProgressBar...): thêm style `Widget<Tên>` vào `Themes/PaneStyles.xaml` trước (chỉ `DynamicResource`, đặt khóa không trùng, có trạng thái hover/pressed/disabled, tắt `FocusVisualStyle`), cập nhật bảng trên, rồi mới dùng. Không viết style riêng bên trong từng widget.

## 8. Control tái sử dụng (Controls/)

- `AnalogClockControl`: đồng hồ kim tự co giãn theo ô, DP `ShowSecondHand`, `SmoothSecond`. Tự dừng timer khi ẩn.
- `GaugeControl`, `SparklineControl`: dùng trong SysMonitor (CPU/RAM gauge, sparkline 60s).
- `PageSlider`: xếp các phần tử con thành từng trang rộng bằng khung và trượt ngang tới `SelectedIndex`; trang không hiện được ẩn hẳn. Mẫu dùng: LunarCalendar.
- `PaneHints` và `IFillPaneWidget`: bật chế độ FillPane.
- `WidgetHost.IsInCard`: attached property gán bởi `WidgetCardView` và cửa sổ desktop, dùng để bỏ viền/bo góc/nền/padding.

Khi viết control mới: đặt trong `Controls/`, namespace `MiniDashboard.Controls`, không phụ thuộc ViewModel của widget nào, cấu hình bằng DependencyProperty, tự co giãn (không `Width`/`Height` cứng), màu theo mục 6, dừng timer và animation khi `!IsVisible` hoặc `Unloaded`.

## 9. Chuẩn chữ, khoảng cách, bo góc

| Thành phần | Giá trị |
|---|---|
| Số liệu lớn (nhiệt độ hiện tại) | 44 đến 48, `Light` |
| Icon lớn (hiện tại) / icon hàng ngày / icon dải giờ | 44 / 15 / 18 |
| Nội dung chính | 12 đến 13 |
| Tiêu đề mục | 12 `SemiBold` (`WidgetSectionTitle`) |
| Chú thích | 11 `MutedBrush` (`WidgetCaption`) |
| Nút, ComboBox | cao 24, chữ 11 |
| Bo góc | thẻ 12, hộp con 8, nút/ô nhập 6 |
| Khoảng cách | 6 (trong nhóm), 10 (giữa hàng), 14 (giữa mục) |
| Hover phủ mờ / nhấn | phủ 0.08 / opacity 0.85 |

Văn bản giao diện bằng tiếng Việt, ngày giờ theo `vi-VN` (vd `dd/MM`, `HH:mm`). Tooltip cho mọi nút chỉ có icon.

## 10. Dữ liệu và bí mật

- Cấu hình riêng từng instance: đăng ký input, xem mục 4b. Gỡ thẻ là mất cài đặt của thẻ đó, nên nội dung quan trọng của người dùng phải lưu chỗ khác.
- Dữ liệu người dùng lớn hoặc có quan hệ: bảng SQLite theo quy ước ARCHITECTURE mục 5 (Id GUID, UTC, xóa mềm). Dữ liệu tĩnh (danh sách, bảng giá) để trong `Resources/Data/*.json` hoặc hằng trong code, không lưu vào DB.
- Không commit bí mật (`Resources/credentials.json`, token). Token lưu file trong `%LocalAppData%\MiniDashboard\`.

## 11. Mạng và lỗi

- Một `HttpClient` static dùng chung, có `Timeout`, có `User-Agent`.
- Mọi lần gọi nhận `CancellationToken`; `OnHidden` huỷ, đổi tham số (vd đổi thành phố) huỷ lần gọi cũ rồi gọi lại với cờ ép buộc.
- Thất bại: hiện thông báo ngắn bằng `WarnBrush`, giữ dữ liệu cũ đang hiển thị, đặt thời gian chờ (`_retryAfterUtc`, khoảng 1 phút) để `OnTick` không gọi lại mỗi giây. Nút làm mới thủ công bỏ qua thời gian chờ.
- Đang tải: một dòng chữ phụ có `↻` màu `AccentBrush`, không chặn thao tác.
- Chu kỳ làm mới hợp lý theo loại dữ liệu (thời tiết 15 phút, Gmail theo `PollIntervalSeconds` tối thiểu 15 giây).

**Ngoại lệ GitHubWatch** cần báo PR mới và build lỗi khi Dashboard ở khay. `Definition.Create` gọi `StartWatching` ngay cả khi chưa từng `OnShown`. Khi `background` bật (mặc định), ẩn vẫn giữ lượt theo dõi đang chạy và dùng `Task.Delay` có huỷ, cách nhau ít nhất 5 phút. Tắt thì ẩn sẽ huỷ ngay. Gỡ thẻ luôn dừng. Nút ↻ không vượt thời hạn GitHub yêu cầu chờ. Token Git chỉ ở bộ nhớ.

## 12. Kiểm thử thủ công trước khi coi là xong

1. Theme tối và theme sáng (vd Carbon Ice và Glacier Blue).
2. Thẻ Board hẹp và thấp: nội dung không vỡ, cuộn được.
3. Đưa ra desktop: bật và tắt Liquid Glass, kéo góc đổi cỡ, không còn mảng nền đặc hay chữ đen.
4. Đưa về Dashboard: trạng thái giữ nguyên, không tải lại.
5. Thu Dashboard xuống tray: widget trên Board dừng, widget trên desktop vẫn chạy.
6. Ngắt mạng: có thông báo lỗi, không gọi lại liên tục; có mạng thì hồi phục.
7. Thoát và mở lại: lựa chọn, vị trí, cỡ vẫn còn.
8. Màn hình phụ khác DPI: chữ nét, kính khớp hình nền.
9. Hover mọi nút và ComboBox: không viền chấm focus.

## 13. Điều không được làm (lỗi đã gặp thật)

| Đừng | Vì |
|---|---|
| `Width`/`Height` cứng trên View | Widget bị khoá ở khung thiết kế, thành nhỏ xíu hoặc bị cắt |
| Chỉ dùng `ctl:PaneHints.FillPane` trên View mà quên `IFillPaneWidget` | Có trường hợp cờ không được nhận; luôn bật cả hai |
| Control mặc định (ComboBox sáng, nút xám, thanh cuộn to) | Lạc tông trên theme tối |
| Dùng key brush chưa được định nghĩa | `DynamicResource` thiếu key không báo lỗi, chữ rơi về màu mặc định |
| `Cities.First(...)` trên dữ liệu đã lưu | Danh sách đổi là widget văng exception khi tạo |
| Gán property trong constructor ViewModel | Kích hoạt `OnXxxChanged`: lưu settings, gọi mạng ngay cả khi widget chưa hiện |
| Thử lại API trong `OnTick` ngay khi lỗi | Gọi mỗi giây khi mất mạng |
| `if (IsLoading) return;` cho cả thao tác đổi tham số | Đổi lựa chọn khi đang tải bị bỏ qua, hiển thị dữ liệu của lựa chọn cũ |
| Timer riêng chạy khi widget ẩn | Tốn CPU cả ngày |
| Giữ tham chiếu `SolidColorBrush` lâu dài hoặc `Freeze` brush của theme | Đổi theme không cập nhật |
| Logic nghiệp vụ trong code-behind | Vi phạm MVVM của dự án |
| Trigger `ctl:WidgetHost.IsInCard` chỉ đặt `Margin="0"` mà quên `Padding="0"` | `Padding` gốc (8) vẫn còn hiệu lực dù Margin đã về 0, để lại khoảng trắng quanh nội dung trong Board (gặp ở SysMonitor/Weather, GmailInbox đặt đủ cả hai nên không bị) |
| `ResizeStrip`/vùng kéo đè lên cạnh thẻ đặt trong một `RowDefinition` riêng | Hàng đó luôn chiếm không gian layout dù nền trong suốt, để lại dải trống cố định dưới mọi thẻ Board; phải đặt đè lên (`VerticalAlignment="Bottom"`, không `RowDefinition` riêng) |
| Ẩn thẻ Board bằng `Visibility="Collapsed"`/`Hidden` trong lúc đang có control con giữ `Mouse Capture` | Gỡ phần tử khỏi cây trực quan khiến WPF tự huỷ Capture ngay lập tức, thao tác kéo/resize kết thúc đột ngột; dùng `Opacity=0` + `IsHitTestVisible=False` thay vì Collapsed |
| Màu chữ hoặc nền cứng trong widget | Không đổi theo theme và kính trên desktop |
| `ObservableCollection` đổi thứ tự bằng `RemoveAt`+`Insert` khi phần tử là widget đang hiển thị | WPF coi là xoá-rồi-thêm, huỷ container cũ (chạy lại `OnHidden`/`OnShown`); dùng `ObservableCollection<T>.Move` |

## 14. Mẫu prompt Kilo cho một bước

```
Bước X-1: <việc cần làm, một câu>

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: <danh sách file>

Việc cần làm: <các việc đánh số; đoạn code quan trọng dán nguyên văn>

Xong thì trả lời đúng một dòng: "Bước X-1 đã xong giờ đợi prompt bước X-2".
```

Một widget mới thường gồm: (1) style hoặc control dùng chung còn thiếu, (2) Models/Definition kèm Inputs + đăng ký, (3) ViewModel, (4) View FillPane, (5) cập nhật `CONTEXT.md`, `README.md`, `ARCHITECTURE.md`.

## 15. Trạng thái widget hiện tại

| Widget | Trạng thái | Ghi chú |
|---|---|---|
| Clock | Đã có | Mặt số hoặc kim (nút 🕒 hoặc cửa sổ cài đặt), 12/24 giờ, có/không giây; FillPane |
| KoiPond | Đã có | Nền hồ luôn tối để cá nổi trên cả theme sáng |
| GmailInbox | Đã có | FillPane, OAuth chỉ đọc; `Border.Style` inline đặt đủ `Padding="0"` trong trigger `IsInCard` |
| Weather | Đã có | Open-Meteo, 34 tỉnh/thành, FillPane, icon và nhiệt độ theo `AccentBrush`, chu kỳ làm mới chỉnh được (mặc định 15 phút) |
| SysMonitor | Đã có | CPU/RAM gauge, Mạng ↓/↑ + tốc độ đọc Ổ đĩa, sparkline 60s; FillPane; chạy đúng trên Board và Desktop |
| YouTubeAudio | Đã có | FillPane |
| LunarCalendar | Đã có | 3 trang trượt ngang; ngày tự thêm lưu ở bảng `PersonalDays`, không lưu trong settings của thẻ |
| Notes | Đã có | Ghi chú tự do, chỉnh được cỡ chữ; nội dung lưu ở `AppSettings` khoá `notes.text` qua `NotesStore`, không lưu trong settings của thẻ; FillPane |
| AiQuota | Đã có | Hạn mức Claude và Codex, đọc qua CLI đã đăng nhập (`QuotaCli`), không đọc token; FillPane |
| Launcher | Đã có | Mở nhanh ứng dụng, file, thư mục, link và lệnh theo nhóm. Kéo thả, sửa bằng `PageSlider`, hoàn tác 10 giây từ lúc xoá (`TimeProvider` và `OnTick`). Mở tuần tự, theo dõi lệnh ẩn riêng. Nội dung ở `launcher.data`, FillPane |
| GitHubWatch | Đã có | PR chờ merge, build, chọn dự án qua PageSlider, thông báo khi ẩn theo mục 11, FillPane |
| Clipboard | Đã có | FillPane, PageSlider, chữ và ảnh, ghim và hoàn tác. Kho DPAPI riêng, theo dõi lúc ẩn theo ngoại lệ mục 4. |
| Todo, Pomodoro, Pet, Garden, Relax | Kế hoạch | Xem ARCHITECTURE mục 7 và 10 |

## 16. Hướng dẫn tạo mới một widget khung rỗng

Làm theo thứ tự, mỗi bước chạy `dotnet build` phải 0 error trước khi sang bước tiếp theo.

### Bước 1: Tạo thư mục

Tạo `Widgets/Foo/`.

### Bước 2: Tạo file Definition và đăng ký input cài đặt

`Widgets/Foo/FooDefinition.cs`
```csharp
using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Foo;

public sealed class FooDefinition : IWidgetDefinition
{
    public string Key => "foo";
    public string DisplayName => "Foo";
    public string Icon => "🧩";
    public WidgetSize DefaultSize => WidgetSize.Normal;
    public bool AllowMultiple => true;

    public double DesignWidth => 280;
    public double DesignHeight => 360;

    public const string DemoText = "demotext";
    public const string DemoNumber = "demonumber";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.Text(DemoText, "Lời chào", "Xin chào"),
        WidgetInput.Number(DemoNumber, "Số lượng", 5, min: 1, max: 10),
    ];

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new FooViewModel(instance);
}
```

### Bước 3: Tạo ViewModel (khung rỗng)

`Widgets/Foo/FooViewModel.cs`
```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Foo;

public sealed partial class FooViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private bool _isShown;

    public FooViewModel(WidgetInstance instance) : base(instance)
    {
        // Gán FIELD thôi, không gán property, không gọi mạng, không Settings.Set.
    }

    public override void OnShown()  { _isShown = true; }
    public override void OnHidden() { _isShown = false; }
    public override void OnTick(DateTime nowUtc)
    {
        if (!_isShown) return;
    }
    protected override void OnDispose() { _isShown = false; }
}
```

### Bước 4: Tạo View FillPane (khung rỗng)

`Widgets/Foo/FooView.xaml`
```xml
<UserControl x:Class="MiniDashboard.Widgets.Foo.FooView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:ctl="clr-namespace:MiniDashboard.Controls"
             ctl:PaneHints.FillPane="True"
             MinWidth="220" MinHeight="180"
             Foreground="{DynamicResource TextBrush}">
  <Border>
    <Border.Style>
      <Style TargetType="Border">
        <Setter Property="Background" Value="{DynamicResource SurfaceBrush}"/>
        <Setter Property="BorderBrush" Value="{DynamicResource BorderBrush}"/>
        <Setter Property="BorderThickness" Value="1"/>
        <Setter Property="CornerRadius" Value="12"/>
        <Setter Property="Padding" Value="8"/>
        <Style.Triggers>
          <Trigger Property="ctl:WidgetHost.IsInCard" Value="True">
            <Setter Property="BorderThickness" Value="0"/>
            <Setter Property="CornerRadius" Value="0"/>
            <Setter Property="Background" Value="Transparent"/>
            <Setter Property="Margin" Value="0"/>
            <Setter Property="Padding" Value="0"/>
          </Trigger>
        </Style.Triggers>
      </Style>
    </Border.Style>
    <Grid>
      <Grid.RowDefinitions>
        <RowDefinition Height="Auto"/>
        <RowDefinition Height="*"/>
        <RowDefinition Height="Auto"/>
      </Grid.RowDefinitions>

      <!-- Tiêu đề -->
      <TextBlock Grid.Row="0" Text="Foo widget"
                 Style="{DynamicResource WidgetSectionTitle}"
                 Margin="0,0,0,10"/>

      <!-- Nội dung cuộn -->
      <ScrollViewer Grid.Row="1"
                    VerticalScrollBarVisibility="Auto"
                    HorizontalScrollBarVisibility="Disabled">
        <TextBlock Text="{Binding ...}"
                   TextWrapping="Wrap"
                   Foreground="{DynamicResource TextBrush}"/>
      </ScrollViewer>

      <!-- Trạng thái -->
      <TextBlock Grid.Row="2" Text="Sẵn sàng"
                 Style="{DynamicResource WidgetCaption}"
                 Margin="0,8,0,0"/>
    </Grid>
  </Border>
</UserControl>
```

`Widgets/Foo/FooView.xaml.cs` (code-behind trống, chỉ khởi tạo component):
```csharp
using System.Windows.Controls;

namespace MiniDashboard.Widgets.Foo;

public partial class FooView : UserControl
{
    public FooView() => InitializeComponent();
}
```

### Bước 5: Đăng ký widget

1. Mở `App.xaml.cs`, thêm `using MiniDashboard.Widgets.Foo;` và dòng:
   ```csharp
   sc.AddSingleton<IWidgetDefinition, FooDefinition>();
   ```
   (gộp vào block đăng ký định nghĩa widget hiện có, ví dụ bên cạnh `WeatherDefinition`).

2. Mở `Resources/WidgetTemplates.xaml`, khai báo namespace và thêm template:
   ```xml
   xmlns:foo="clr-namespace:MiniDashboard.Widgets.Foo"
   ...
   <DataTemplate DataType="{x:Type foo:FooViewModel}">
     <foo:FooView/>
   </DataTemplate>
   ```

### Bước 6: Build và kiểm thử

Chạy `dotnet build -c Debug` và `dotnet build -c Release`, phải 0 error. Sau đó kiểm thử theo mục 12 (cả Board lẫn Desktop, cả theme tối lẫn sáng, thu mở tray, ngắt mạng).
