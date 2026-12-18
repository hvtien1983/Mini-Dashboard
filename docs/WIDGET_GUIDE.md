# WIDGET_GUIDE: quy tắc tạo widget cho Mini Dashboard

Cập nhật 18/12/2026, khớp code hiện tại (Clock, KoiPond, GmailInbox, Weather, SysMonitor), bao gồm cả chế độ Board (xem `ARCHITECTURE.md` mục 8b). Đọc kèm `CONTEXT.md` (ngữ cảnh ngắn) và `ARCHITECTURE.md` (thiết kế). Tài liệu này là luật cho mọi widget mới; người và AI (Kilo) đều phải tuân theo. Bản này thay thế hoàn toàn bản cũ.

## 1. Mô hình hiện tại

- Cửa sổ có hai chế độ bố cục, chọn trong Cài đặt: **Pane** (1 hoặc 2 ô, mỗi ô một widget chọn bằng ComboBox ở góc dưới trái) và **Board** (nhiều widget cùng lúc, xếp thành thẻ theo cột kiểu Pinterest — `MasonryPanel`/`WidgetCardView`/`BoardViewModel`, xem `ARCHITECTURE.md` mục 8b). **Mọi widget phải chạy đúng ở cả hai chế độ**, không riêng Pane. **Không có tab/Page** trong giao diện hiện tại (mô hình `DashboardPage` trong ARCHITECTURE chỉ là thiết kế ban đầu).
- Widget có thể xuất hiện ở hai Pane cùng lúc, hoặc nhiều thẻ Board cùng lúc, và `AllowMultiple` cho phép nhiều instance. Mỗi instance có settings riêng.
- Kích thước ô nhỏ nhất thực tế: cửa sổ tối thiểu Dọc 320×420, Ngang 480×300. Khi chia đôi Pane, mỗi ô chỉ còn khoảng 320×190 (chia trên/dưới) hoặc 240×260 (chia trái/phải). Trong Board, thẻ hẹp nhất bằng `MasonryPanel.MinColumnWidth` và có thể cao hơn `CardHeight` mặc định nếu `MinHeight` của chính widget đòi hỏi (xem mục 4). **Widget phải dùng được ở khoảng 220×180.**

## 2. Checklist ngắn (mọi widget mới)

1. Nằm trong `Widgets/<Tên>/`, namespace `MiniDashboard.Widgets.<Tên>`.
2. View chạy **FillPane**: có `ctl:PaneHints.FillPane="True"` **và** ViewModel implement `IFillPaneWidget`. Không `Width`/`Height` cứng, chỉ `MinWidth`/`MinHeight`. Trong Board, `MinHeight` của chính View quyết định thẻ có cao hơn `CardHeight` mặc định hay không — đặt đủ cao để nội dung chính không bị cắt, nhưng đừng quá cao (thẻ mọi widget khác dồn theo cột, quá cao làm Board lệch trông xấu).
3. Khung ngoài là `<Border Style="{DynamicResource WidgetCard}">` (hoặc, nếu widget tự định nghĩa `Border.Style` riêng không `BasedOn`, phải tự thêm `Trigger Property="ctl:WidgetHost.IsInCard" Value="True"` với đủ cả `BorderThickness="0"`, `CornerRadius="0"`, `Background="Transparent"`, `Margin="0"` **và** `Padding="0"` — xem mục 13, lỗi đã gặp).
4. Chỉ `{DynamicResource}` cho màu. Không hard-code màu, không `StaticResource` cho brush.
5. Không dùng Button/ComboBox/ScrollBar mặc định của Windows. Dùng style `Widget*` (mục 6).
6. Constructor ViewModel không có hiệu ứng phụ: không gọi mạng, không `SaveSettings`, không bật timer.
7. Chỉ làm việc khi đang hiện (`OnShown`/`OnHidden`). Ẩn thì dừng timer, huỷ tác vụ.
8. Mạng: có timeout, có huỷ, có thời gian chờ sau lỗi. Không thử lại mỗi giây.
9. Dữ liệu người dùng đã lưu có thể lỗi thời: không `First()` trên danh sách, luôn có đường lùi.
10. Không logic nghiệp vụ trong code-behind (chỉ xử lý giao diện thuần).
11. Nội dung cuộn được khi ô thấp (ScrollViewer), không bị cắt cụt.
12. Qua danh sách kiểm thử ở mục 12 trước khi coi là xong.

## 3. Cấu trúc file

```
Widgets/<Tên>/
  <Tên>Definition.cs    IWidgetDefinition
  <Tên>ViewModel.cs     WidgetViewModelBase (+ IFillPaneWidget)
  <Tên>View.xaml(.cs)   UserControl, FillPane
  <Tên>Settings.cs      class có giá trị mặc định, lưu vào Instance.SettingsJson
  <Tên>Models.cs        DTO và item hiển thị (nếu cần)
```

Definition mẫu (theo `WeatherDefinition`):

```csharp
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

    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
        => new FooViewModel(instance);
}
```

Có **hai chỗ phải thêm dòng** khi tạo widget mới: đăng ký Definition trong `WidgetRegistry`, và thêm `DataTemplate` ViewModel → View trong `Resources/WidgetTemplates.xaml`. Tìm `WeatherDefinition` và `WeatherViewModel` trong solution để thấy đúng hai chỗ đó.

## 4. ViewModel và vòng đời

```csharp
public sealed partial class FooViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private readonly FooSettings _settings;
    private bool _isShown;

    public FooViewModel(WidgetInstance instance) : base(instance)
    {
        _settings = GetSettings<FooSettings>();
        // Chỉ đọc settings và gán FIELD (vd _selectedItem = x). Không gán property
        // (sẽ kích hoạt OnXxxChanged), không gọi mạng, không SaveSettings.
    }

    public override void OnShown()  { _isShown = true;  /* tải nếu dữ liệu cũ, bật animation */ }
    public override void OnHidden() { _isShown = false; /* huỷ tác vụ, dừng timer */ }
    public override void OnTick(DateTime nowUtc) { if (!_isShown) return; /* việc nhẹ, mỗi giây */ }
    public override void Dispose()  { _isShown = false; base.Dispose(); }
}
```

Quy tắc:

- `OnTick` chạy mỗi giây cho mọi widget đang có. Phải rẻ: chỉ so sánh thời gian rồi quyết định có làm việc nặng hay không.
- Animation mượt (>= 15 FPS): dùng timer cục bộ của chính control (mẫu: `AnalogClockControl`, tự chạy ~30 FPS và tự dừng khi `IsVisible == false` hoặc `Unloaded`). Không để timer chạy khi widget ẩn.
- Thay đổi dữ liệu từ luồng nền phải qua `Dispatcher.InvokeAsync`. Kiểm tra `CancellationToken` trước khi áp kết quả.
- Settings: `GetSettings<T>()` (class có `new()`), `SaveSettings(value)`. Ghi khi người dùng đổi lựa chọn hoặc khi có dữ liệu mới đáng lưu, **không ghi mỗi giây**.
- Dữ liệu lưu trong settings có thể do phiên bản cũ ghi. Khi đổi danh sách lựa chọn, thêm hàm `Resolve` có đường lùi (tên cũ → tên mới → gần nhất/mặc định). Mẫu: `WeatherCities.Resolve`.
- `Dispose` huỷ `CancellationTokenSource` và bỏ đăng ký mọi sự kiện/message.

## 5. Giao diện: FillPane là mặc định

Widget FillPane nhận **toàn bộ ô** ở tỉ lệ 1, nền trong suốt, không margin và không bo góc do Pane áp. Vì vậy View tự vẽ khung thẻ bằng `WidgetCard`.

Khung chuẩn:

```xml
<UserControl x:Class="MiniDashboard.Widgets.Foo.FooView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:ctl="clr-namespace:MiniDashboard.Controls"
             ctl:PaneHints.FillPane="True"
             MinWidth="220" MinHeight="180"
             Foreground="{DynamicResource TextBrush}">
  <Border Style="{DynamicResource WidgetCard}">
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
- Chế độ không FillPane (Viewbox ở `DesignWidth × DesignHeight`) chỉ dành cho widget rất nhỏ, đơn giản. Widget mới mặc định FillPane.
- Control chỉ hiện khi rê chuột (mẫu nút 🕒 của Clock): đặt trong `Border` có `Opacity` 0 và `DataTrigger` theo `IsMouseOver` của Grid gốc (đặt `Background="Transparent"` để Grid nhận chuột), nút `Focusable="False"`.

## 6. Tài nguyên màu: chỉ DynamicResource

`ThemeService` thay các brush lúc chạy khi đổi theme hoặc độ trong suốt. Vì vậy mọi màu phải là `{DynamicResource ...}`.

| Key | Ý nghĩa | Dùng cho |
|---|---|---|
| `BgBrush` | Nền cửa sổ, alpha theo độ trong suốt | Mặt đồng hồ, nền sâu |
| `SurfaceBrush` | Mặt thẻ, alpha theo độ trong suốt | Thẻ widget, nền nút/ô nhập |
| `HeaderBrush` | Thanh tiêu đề, luôn đặc | Chỉ TitleBar |
| `SolidBgBrush` | Nền luôn đặc | Popup, dropdown, cửa sổ phụ |
| `AccentBrush` | Màu nhấn của theme (cùng màu kim giây đồng hồ) | Số liệu chính, icon trạng thái, nút đang chọn, viền khi hover |
| `TextBrush` | Chữ chính | Nội dung, tiêu đề |
| `MutedBrush` | Chữ phụ | Chú thích, giá trị phụ (vd nhiệt độ thấp nhất) |
| `BorderBrush` | Viền | Viền thẻ con, đường kẻ |
| `WarnBrush` | Cảnh báo/lỗi, cố định, không đổi theo theme | Thông báo lỗi |

Quy ước dùng màu:

- Số liệu chính và icon trạng thái: `AccentBrush`. Giá trị phụ: `MutedBrush`. Còn lại: `TextBrush`.
- Emoji hiển thị đơn sắc theo `Foreground`, nên tô được bằng `AccentBrush` (cách Weather làm).
- `WarnBrush` không phải brush của theme: được định nghĩa một lần trong `Themes/DarkTheme.xaml`, không lặp ở nơi khác.
- Trong code C#, không tạo `SolidColorBrush` cố định và không giữ tham chiếu brush lâu dài (brush bị thay object khi đổi theme). Dùng `SetResourceReference` (mẫu: vạch chia của `AnalogClockControl`).
- `Opacity` chỉ dùng cho hiệu ứng (hover, nhấn, tắt), không dùng để tự pha màu.

## 7. Style và control dùng chung (Themes/PaneStyles.xaml)

| Style | Áp cho | Mô tả |
|---|---|---|
| `WidgetBtn` | `Button` | Nút chữ cao 24, bo 6, hover viền `AccentBrush` + lớp phủ mờ, nhấn giảm opacity, không viền focus |
| `WidgetIconBtn` | `Button` | Nút vuông 24 cho icon (↻, ✕, 🕒) |
| `WidgetComboBox` | `ComboBox` | Ô chọn gọn cao 24, dropdown nền `SolidBgBrush`, thanh cuộn mảnh |
| `WidgetComboBoxItem` | `ComboBoxItem` | Đã gắn sẵn trong `WidgetComboBox`, không cần tự gán |
| `ThinScrollBar` | `ScrollBar` | **Ngầm định cho toàn app**: thanh cuộn mảnh (vùng bấm 8px, thân thấy 5px), không cần gán |
| `WidgetCard` | `Border` | Khung thẻ ngoài của widget: Margin 8, Padding 14, bo 10, nền `SurfaceBrush` |
| `WidgetSectionTitle` | `TextBlock` | Tiêu đề mục: 12 SemiBold `TextBrush` |
| `WidgetCaption` | `TextBlock` | Chữ phụ: 11 `MutedBrush` |
| `HeaderBtn` | `Button` | **Chỉ cho TitleBar** |
| `PaneComboBox`, `PaneSplitter` | Pane | **Chỉ cho Pane** (chọn widget, thanh chia) |

Cách dùng: `Style="{DynamicResource WidgetBtn}"`. Không đặt `Background`, `Foreground`, `BorderBrush`, `Height`, `FontSize` cục bộ trên control đã có style (trừ cỡ chữ của `TextBlock` dùng `WidgetCaption` khi cần).

**Cần control mới** (ToggleButton, CheckBox, Slider, TextBox, ProgressBar...): thêm style `Widget<Tên>` vào `Themes/PaneStyles.xaml` trước (chỉ `DynamicResource`, đặt khóa không trùng, có trạng thái hover/pressed/disabled, tắt `FocusVisualStyle`), cập nhật bảng trên, rồi mới dùng. Không viết style riêng bên trong từng widget.

## 8. Control tái sử dụng (Controls/)

- `AnalogClockControl`: đồng hồ kim tự co giãn theo ô (`Viewbox` bên trong), DP `ShowSecondHand`, `SmoothSecond`. Dùng `DynamicResource`/`SetResourceReference` nên theo theme. Tự dừng timer khi ẩn.
- `PaneHints` và `IFillPaneWidget`: bật chế độ FillPane.
- Kế hoạch: `Gauge`, `Sparkline`, `RingProgress`, `FlipDigit`.

Khi viết control mới: đặt trong `Controls/`, namespace `MiniDashboard.Controls`, không phụ thuộc ViewModel của widget nào, cấu hình bằng DependencyProperty, tự co giãn (không `Width`/`Height` cứng), màu theo mục 6, dừng timer và animation khi `!IsVisible` hoặc `Unloaded`.

## 9. Chữ, khoảng cách, bo góc

| Thành phần | Giá trị |
|---|---|
| Số liệu lớn (nhiệt độ hiện tại) | 44 đến 48, `Light` |
| Icon lớn (hiện tại) / icon hàng ngày / icon dải giờ | 44 / 15 / 18 |
| Nội dung chính | 12 đến 13 |
| Tiêu đề mục | 12 `SemiBold` (`WidgetSectionTitle`) |
| Chú thích | 11 `MutedBrush` (`WidgetCaption`) |
| Nút, ComboBox | cao 24, chữ 11 |
| Bo góc | thẻ 10, hộp con 8, nút/ô nhập 6, con trượt 2.5 |
| Khoảng cách | 6 (trong nhóm), 10 (giữa hàng), 14 (giữa mục) |
| Hover phủ mờ / nhấn | phủ 0.08 / opacity 0.85 |

Văn bản giao diện bằng tiếng Việt, ngày giờ theo `vi-VN` (vd `dd/MM`, `HH:mm`). Tooltip cho mọi nút chỉ có icon.

## 10. Dữ liệu và bí mật

- Cấu hình riêng từng instance: class settings với giá trị mặc định, lưu qua `SaveSettings`. Thêm thuộc tính mới luôn kèm giá trị mặc định để settings cũ vẫn đọc được.
- Dữ liệu người dùng lớn hoặc có quan hệ: bảng SQLite theo quy ước ARCHITECTURE mục 5 (Id GUID, UTC, xóa mềm). Dữ liệu tĩnh (danh sách, bảng giá) để trong `Resources/Data/*.json` hoặc hằng trong code, không lưu vào DB.
- Không commit bí mật (`Resources/credentials.json`, token). Token lưu file trong `%LocalAppData%\MiniDashboard\`.

## 11. Mạng và lỗi

- Một `HttpClient` static dùng chung, có `Timeout`, có `User-Agent`.
- Mọi lần gọi nhận `CancellationToken`; `OnHidden` huỷ, đổi tham số (vd đổi thành phố) huỷ lần gọi cũ rồi gọi lại với cờ ép buộc.
- Thất bại: hiện thông báo ngắn bằng `WarnBrush`, giữ dữ liệu cũ đang hiển thị, đặt thời gian chờ (`_retryAfterUtc`, khoảng 1 phút) để `OnTick` không gọi lại mỗi giây. Nút làm mới thủ công bỏ qua thời gian chờ.
- Đang tải: một dòng chữ phụ có `↻` màu `AccentBrush`, không chặn thao tác.
- Chu kỳ làm mới hợp lý theo loại dữ liệu (thời tiết 15 phút, Gmail theo `PollIntervalSeconds` tối thiểu 15 giây).

## 12. Kiểm thử thủ công trước khi coi là xong

1. Chạy ở cả theme tối và theme sáng (ví dụ Midnight Indigo và Paper Cloud); độ trong suốt 100% và 20%.
2. Cửa sổ nhỏ nhất ở Dọc và Ngang; bật chia đôi (cả chia trên/dưới và trái/phải): nội dung không vỡ, cuộn được.
3. Phóng to cửa sổ: nội dung giãn hợp lý, không dồn một góc.
4. Thu xuống tray: CPU về gần 0%, không còn gọi mạng hay chạy animation.
5. Mở lại: dữ liệu hiện ngay, tự làm mới nếu đã cũ.
6. Ngắt mạng: có thông báo lỗi, không gọi lại liên tục. Có mạng lại: bấm làm mới hoặc chờ là hồi phục.
7. Thoát và mở lại app: lựa chọn của widget vẫn còn.
8. Kéo sang màn hình phụ có DPI khác: chữ và nét vẫn nét, không lệch.
9. Rê chuột lên mọi nút và ComboBox: hover, nhấn, không viền chấm focus.

## 13. Điều không được làm (lỗi đã gặp thật)

| Đừng | Vì |
|---|---|
| `Width`/`Height` cứng trên View | Widget bị khoá ở khung thiết kế, thành nhỏ xíu hoặc bị cắt (Clock, Weather trước đây) |
| Chỉ dùng `ctl:PaneHints.FillPane` trên View mà quên `IFillPaneWidget` | Có trường hợp cờ không được nhận; luôn bật cả hai |
| Control mặc định (ComboBox sáng, nút xám, thanh cuộn to) | Lạc tông trên theme tối (Gmail, Weather trước đây) |
| Dùng key brush chưa được định nghĩa (như `WarnBrush` trước bước H-1) | `DynamicResource` thiếu key không báo lỗi, chữ rơi về màu mặc định |
| `Cities.First(...)` trên dữ liệu đã lưu | Danh sách đổi là widget văng exception khi tạo |
| Gán property trong constructor ViewModel | Kích hoạt `OnXxxChanged`: lưu settings, gọi mạng ngay cả khi widget chưa hiện |
| Thử lại API trong `OnTick` ngay khi lỗi | Gọi mỗi giây khi mất mạng |
| `if (IsLoading) return;` cho cả thao tác đổi tham số | Đổi lựa chọn khi đang tải bị bỏ qua, hiển thị dữ liệu của lựa chọn cũ |
| Timer riêng chạy khi widget ẩn | Tốn CPU cả ngày |
| Giữ tham chiếu `SolidColorBrush` lâu dài hoặc `Freeze` brush của theme | Đổi theme không cập nhật |
| Logic nghiệp vụ trong code-behind | Vi phạm MVVM của dự án |
| Trigger `ctl:WidgetHost.IsInCard` chỉ đặt `Margin="0"` mà quên `Padding="0"` | `Padding` gốc của `WidgetCard` (14) vẫn còn hiệu lực dù Margin đã về 0, để lại khoảng trắng quanh nội dung trong Board (gặp ở SysMonitor/Weather, trong khi GmailInbox tự định nghĩa Style riêng và đặt đủ cả hai nên không bị) |
| `ResizeStrip`/vùng kéo đè lên cạnh thẻ đặt trong một `RowDefinition` riêng | Hàng đó luôn chiếm không gian layout dù nền trong suốt, để lại dải trống cố định dưới mọi thẻ Board; phải đặt đè lên (`VerticalAlignment="Bottom"`, không `RowDefinition` riêng) |
| Ẩn thẻ Board bằng `Visibility="Collapsed"`/`Hidden` trong lúc đang có control con giữ `Mouse Capture` | Gỡ phần tử khỏi cây trực quan khiến WPF tự huỷ Capture ngay lập tức, thao tác kéo/resize kết thúc đột ngột; dùng `Opacity=0` + `IsHitTestVisible=False` thay vì Collapsed |
| `ObservableCollection` đổi thứ tự bằng `RemoveAt`+`Insert` (hay `Remove`+`Add`) khi phần tử là widget đang hiển thị | WPF coi là xoá-rồi-thêm, huỷ container cũ (chạy lại `OnHidden`/`OnShown`, tốn tài nguyên, có thể lặp vô ích); dùng `ObservableCollection<T>.Move` |

## 14. Mẫu prompt Kilo cho một bước

```
Bước X-1: <việc cần làm, một câu>

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: <danh sách file>

Việc cần làm: <các việc đánh số; đoạn code quan trọng dán nguyên văn>

Xong thì trả lời đúng một dòng: "Bước X-1 đã xong giờ đợi prompt bước X-2".
```

Một widget mới thường gồm: (1) style hoặc control dùng chung còn thiếu, (2) Models/Settings/Definition + đăng ký, (3) ViewModel, (4) View FillPane, (5) cập nhật `CONTEXT.md`, `README.md`, `ARCHITECTURE.md`.

## 15. Trạng thái widget hiện tại

| Widget | Trạng thái | Ghi chú |
|---|---|---|
| Clock | Đã có | Kiểu số hoặc kim (nút 🕒, lưu `ClockSettings.UseAnalog`); FillPane |
| KoiPond | Đã có | Nền hồ luôn tối để cá nổi trên cả theme sáng |
| GmailInbox | Đã có | FillPane, OAuth chỉ đọc; áp style chung ở Phase G |
| Weather | Đã có | Open-Meteo, 34 tỉnh/thành, FillPane, icon và nhiệt độ theo `AccentBrush` |
| SysMonitor | Đã có | Hàng trên CPU+RAM (gauge), hàng dưới Mạng ↓/↑ + tốc độ đọc Ổ đĩa, sparkline 60s, top process theo RAM; FillPane; chạy đúng trong cả Pane và Board |
| Todo, Pomodoro, Pet, Garden, Relax | Kế hoạch | Xem ARCHITECTURE mục 7 và 10 |
