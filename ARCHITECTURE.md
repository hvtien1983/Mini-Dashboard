# Mini Dashboard — Kiến trúc

> Tài liệu thiết kế. Trạng thái triển khai: xem mục 10. Ngữ cảnh ngắn gọn: xem `CONTEXT.md`.

## 1. Mục tiêu và phạm vi

Widget/dashboard nhỏ cho Windows (mặc định 360×540, resize được), kéo sang màn hình phụ, chạy cả ngày.

- Nền tảng: .NET 8 WPF, MVVM với CommunityToolkit.Mvvm, DPI PerMonitorV2, dark theme.
- Mục tiêu vận hành: nhẹ khi rảnh (CPU gần 0%), mở nhanh, dữ liệu lưu local.
- Ngoài phạm vi hiện tại: tài khoản, cloud, đồng bộ.

## 2. Khái niệm

| Khái niệm | Ý nghĩa |
|---|---|
| **Page** (`DashboardPage`) | Một tab. Có tiêu đề, icon, thứ tự. Chứa nhiều widget. |
| **Widget definition** (`IWidgetDefinition`) | Loại widget, đăng ký trong code (vd `clock`, `sysmon`, `pet`). |
| **Widget instance** (`WidgetInstance`) | Một widget cụ thể nằm trong một Page, lưu trong DB cùng `SettingsJson`. Một loại có thể có nhiều instance (vd 2 đồng hồ khác múi giờ). |
| **Service dùng chung** | Tick, số liệu hệ thống, thưởng/xu, tray, trạng thái cửa sổ. |

Các Page mặc định: **Info**, **Tasks**, **Companion** (thú cưng + vườn cây), **Relax**.

## 3. Cấu trúc thư mục

```
MiniDashboard/
├─ App.xaml(.cs)              // DI container, khởi động, tray
├─ Core/                      // hợp đồng, không phụ thuộc giao diện
│  ├─ IWidgetDefinition.cs
│  ├─ WidgetViewModelBase.cs
│  └─ Messages/               // PomodoroCompleted, TodoCompleted, CoinsChanged, HighCpu...
├─ Data/                      // AppDbContext, DbInitializer, Migrations/
├─ Models/                    // entity DB (EntityBase, DashboardPage, WidgetInstance, Pet, Plant...)
├─ Services/                  // Tick, WidgetRegistry, SystemMetrics, Reward, WindowState, Tray, Backup
├─ ViewModels/                // MainViewModel, PageViewModel
├─ Views/                     // MainWindow
├─ Widgets/
│  ├─ Clock/  SysMonitor/  Todo/  Pomodoro/  Pet/  Garden/  Relax/
│  └─ (mỗi widget: XxxDefinition.cs, XxxViewModel.cs, XxxView.xaml, XxxSettings.cs)
├─ Controls/                  // Gauge, Sparkline, RingProgress, FlipDigit (dùng chung)
├─ Helpers/                   // AppPaths, IconFactory
├─ Themes/                    // DarkTheme.xaml
└─ Resources/                 // WidgetTemplates.xaml, Data/plants.json, Images/, Sounds/
```

Hiện giữ **một project**. Khi cần, mỗi widget có thể tách thành project riêng.

## 4. Hợp đồng widget và service dùng chung

```csharp
public interface IWidgetDefinition
{
    string Key { get; }                 // "clock", "sysmon", "pet", "garden"
    string DisplayName { get; }
    string Icon { get; }
    WidgetSize DefaultSize { get; }     // Compact / Normal / Tall / Fill
    bool AllowMultiple { get; }
    WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance);
}

public abstract class WidgetViewModelBase : ObservableObject, IDisposable
{
    public WidgetInstance Instance { get; }
    public virtual void OnShown() { }                // tab/cửa sổ hiện: bật animation
    public virtual void OnHidden() { }               // tab ẩn/minimize: dừng hẳn
    public virtual void OnTick(DateTime nowUtc) { }  // mỗi 1 giây từ TickService
    public virtual void Dispose() { }
    protected T GetSettings<T>() where T : new();    // đọc Instance.SettingsJson
    protected void SaveSettings<T>(T value);         // ghi lại JSON, báo host lưu DB
}
```

Ghép View với ViewModel bằng `DataTemplate` trong `Resources/WidgetTemplates.xaml` (ViewModel-first).

Service dùng chung:

- **TickService** — một `DispatcherTimer` 1 giây cho mọi widget, cộng "fast tick" ~30 FPS chỉ chạy khi có widget yêu cầu (kim giây mượt, animation thú cưng). Tự dừng khi cửa sổ ẩn hoặc minimize. Đây là điểm quan trọng nhất để chạy cả ngày mà không tốn CPU.
- **WidgetRegistry** — giữ danh sách `IWidgetDefinition`, tạo ViewModel từ `WidgetInstance`.
- **SystemMetricsService** — lấy mẫu CPU/RAM/Disk/Net mỗi giây một lần, chia sẻ cho mọi widget, có bộ đệm vòng 60 mẫu cho sparkline.
- **RewardService** — nghe message, ghi sổ xu và XP.
- **WindowStateService** — lưu vị trí/kích thước/Topmost vào `settings.json`.
- **TrayService** — icon khay hệ thống: Hiện/Ẩn, Thoát.

## 5. Cơ sở dữ liệu local (SQLite + EF Core 8)

**Vị trí và chế độ**

- DB: `%LocalAppData%\MiniDashboard\minidashboard.db`. `settings.json` của cửa sổ vẫn ở `%AppData%\MiniDashboard\`, vì cần đọc trước khi mở DB.
- Bật `PRAGMA journal_mode=WAL`.
- Dùng `IDbContextFactory<AppDbContext>`, mở context ngắn cho mỗi thao tác.
- Cập nhật schema bằng EF Migrations (`Data/Migrations`).

**Quy ước mọi bảng** (tương thích để sau này chuyển widget sang BizNext Manager hoặc thêm đồng bộ):

- `Id` kiểu GUID, `CreatedAtUtc`, `UpdatedAtUtc` (tự cập nhật khi `SaveChanges`), `DeletedAtUtc` (xóa mềm, có global query filter).
- Mọi thời gian lưu **UTC**.
- Dữ liệu game tĩnh (loài cây, giai đoạn, giá) nằm trong `Resources/Data/plants.json`. DB chỉ lưu **trạng thái người chơi**.

**Các bảng**

| Bảng | Mục đích | Cột chính |
|---|---|---|
| `AppSettings` | cài đặt khóa-giá trị, cờ seed, `ui.bg.color`, `ui.bg.opacity` | Key (PK), Value, UpdatedAtUtc |
| `Pages` | các tab | Title, Icon, SortOrder |
| `WidgetInstances` | widget trong tab | PageId, WidgetKey, SortOrder, Size, SettingsJson |
| `TodoItems` | việc cần làm | Title, Note, IsDone, DueAtUtc, Priority, SortOrder, CompletedAtUtc |
| `PomodoroSessions` | lịch sử tập trung | TodoItemId?, Kind, PlannedSeconds, ActualSeconds, StartedAtUtc, Completed |
| `Pets` | thú cưng | Name, Species, Stage, Satiety, Happiness, Energy, Cleanliness, Xp, Level, IsSleeping, LastTickUtc |
| `PetEvents` | nhật ký chăm sóc | PetId, Type, AtUtc |
| `Plants` | cây đang trồng | PlotIndex, SpeciesKey, Stage, Growth, Water, Health, PlantedAtUtc, LastWateredUtc, LastTickUtc, State |
| `InventoryItems` | kho đồ | ItemKey (`seed.sunflower`, `food.fish`), Quantity |
| `CurrencyLedger` | sổ xu, chỉ thêm dòng; số dư = tổng Delta | Delta, Reason, RefId, AtUtc |
| `GameScores` | điểm mini-game | GameKey, Score, PlayedAtUtc |
| `MetricSamples` *(tùy chọn)* | lịch sử hệ thống, gộp theo phút, giữ 7 ngày | TimestampUtc, Cpu, RamUsedMb, NetUp, NetDown |

Quan hệ: `Pages 1─n WidgetInstances`, `Pets 1─n PetEvents`, `TodoItems 1─n PomodoroSessions` (tùy chọn).

**Mô phỏng thú cưng và cây theo thời gian, không tick liên tục.** Chỉ lưu `LastTickUtc`; khi mở app (và mỗi vài giây khi đang hiện) tính bù theo thời gian đã trôi. Hàm là hàm thuần nên test dễ:

```csharp
public static class PetSimulator
{
    const double MaxOfflineHours = 12;   // vắng lâu chỉ buồn, không chết
    public static void Advance(Pet p, DateTime nowUtc)
    {
        var h = Math.Min((nowUtc - p.LastTickUtc).TotalHours, MaxOfflineHours);
        p.Satiety   = Math.Clamp(p.Satiety - 4 * h, 0, 100);
        p.Happiness = Math.Clamp(p.Happiness - (p.Satiety < 20 ? 6 : 2) * h, 0, 100);
        p.Energy    = p.IsSleeping ? Math.Min(100, p.Energy + 12 * h) : Math.Max(0, p.Energy - 3 * h);
        p.LastTickUtc = nowUtc;
    }
}
```

Cây tương tự: `Growth` tăng theo giờ thực chia cho `stageHours` của loài, nhân hệ số nước; `Water` giảm dần; thiếu nước quá ngưỡng thì `State = Wilted` (cứu được bằng cách tưới lại). Ghi DB kiểu debounce (30–60 giây một lần và khi thoát).

Ví dụ `plants.json`:

```json
{ "sunflower": { "name": "Hướng dương", "stageHours": [0, 6, 24, 48, 72], "seedPrice": 20, "harvestCoins": 60 } }
```

## 6. Giao tiếp giữa các widget

Dùng `WeakReferenceMessenger` (có sẵn trong CommunityToolkit.Mvvm), các widget không tham chiếu trực tiếp nhau.

| Message | Phát bởi | Người nghe |
|---|---|---|
| `PomodoroCompletedMessage(int Minutes)` | Pomodoro | RewardService, Garden (cây lớn nhanh hơn) |
| `TodoCompletedMessage(Guid TodoId)` | Todo | RewardService |
| `CoinsChangedMessage(int Balance)` | RewardService | Pet, Garden (cập nhật số dư) |
| `HighCpuMessage(double Percent)` | SysMonitor | Pet (toát mồ hôi) |

Vòng lặp chơi: làm việc (Todo, Pomodoro) → nhận xu → mua thức ăn và hạt giống → chăm thú cưng và cây.

## 7. Danh mục widget

| Widget | Page | Nội dung | Ghi chú kỹ thuật |
|---|---|---|---|
| **Clock** | Info | Số lớn / analog / dạng chữ; 12/24h, giây, múi giờ; ngày, âm lịch | Kim giây mượt dùng fast tick, chỉ khi widget hiện |
| **SysMonitor** | Info | 3 gauge CPU/RAM/Disk, sparkline 60 giây CPU và mạng, top 3 tiến trình | CPU: `PerformanceCounter("Processor Information", "% Processor Utility", "_Total")`; RAM: P/Invoke `GlobalMemoryStatusEx`; mạng: hiệu số `GetIPv4Statistics()`; nhiệt độ/GPU qua `LibreHardwareMonitorLib` (có thể cần admin, hiện N/A nếu không đọc được) |
| **Todo** | Tasks | Thêm/hoàn thành/xóa/sắp xếp việc | Lưu `TodoItems` |
| **Pomodoro** | Tasks | Hẹn giờ tập trung, nghỉ ngắn/dài | Lưu `PomodoroSessions`, phát message |
| **Pet** | Companion | 4 chỉ số, hành động: ăn, chơi, ngủ, tắm, vuốt ve; tiến hóa theo XP (Trứng → Con → Lớn → Trưởng thành) | Máy trạng thái `Idle/Happy/Hungry/Sleepy/Sleeping/Sad/Eating`; MVP bằng emoji + Storyboard, sau nâng lên sprite sheet; báo đói qua tray balloon |
| **Garden** | Companion | 3 ô đất; Hạt → Mầm → Cây con → Ra hoa → Quả; thu hoạch ra xu/hạt | Lớn theo thời gian thực + cần tưới; mỗi Pomodoro xong tăng tốc |
| **Relax** | Relax | Trình phát nhạc, 2048/Snake, thở 4-7-8 | NAudio cho âm thanh; lưu `GameScores` |

Ý khác, nhỏ và dễ: thời tiết (Open-Meteo, không cần key), nhắc uống nước/nghỉ mắt, đếm ngược sự kiện, habit tracker có chuỗi ngày, ghi chú nhanh.

## 8. Hiệu năng và vận hành

- Một timer dùng chung; timer và animation **dừng** khi cửa sổ ẩn, minimize, hoặc tab không được chọn.
- Chỉ Page đang chọn nhận `OnTick`.
- Ghi DB debounce; không ghi mỗi giây.
- Backup DB mỗi tuần, giữ 5 bản; có nút xuất JSON.
- Chỉ chạy một bản (Mutex); tùy chọn tự khởi động cùng Windows (khóa Run trong registry).
- Thu nhỏ = `Hide()` và luôn có tray icon để mở lại.

**TitleBar** (cửa sổ `WindowStyle=None`, tự vẽ):

- Các nút từ trái sang phải: **⚙ Cài đặt · 📌 Ghim · — Thu nhỏ (xuống tray) · ☐/❐ Phóng to/Khôi phục**. Không có nút ✕: chỉ thoát qua tray (**Thoát**), chuột phải icon taskbar (khi cửa sổ đang hiện) hoặc Alt+F4.
- ⚙ mở `SettingsWindow`, hiện là cửa sổ rỗng, nội dung viết sau.
- Phóng to dùng hook `WM_GETMINMAXINFO` (`Helpers/MaximizeHook.cs`) để nằm trong vùng làm việc, không che taskbar. Khi phóng to thì bỏ bo góc.
- Khi phóng to, TitleBar tự ẩn: nó là lớp phủ cao 36px, `HeaderRow` co về 0, và một "vùng nóng" 4px ở mép trên làm TitleBar hiện ra khi rê chuột (ẩn lại sau 0,5 giây rời chuột).
- Double-click TitleBar để phóng to/khôi phục; đang phóng to thì không kéo cửa sổ.
- `settings.json` luôn lưu cỡ và vị trí **thường** (qua `RestoreBounds`); app luôn khởi động ở cỡ thường.

**Theme nền** (`Services/ThemeService.cs`):

- Cài đặt gồm màu nền (1 trong 24 màu của `ThemePresets`, hoặc màu mặc định `#1E1E2E`) và độ trong suốt 20–100%. Lưu trong `AppSettings` với khóa `ui.bg.color`, `ui.bg.opacity`.
- `ThemeService` thay các brush trong `Application.Current.Resources` lúc chạy; mọi cửa sổ dùng `{DynamicResource}` nên đổi ngay. Các brush: `BgBrush` và `SurfaceBrush` (có alpha theo độ trong suốt), `HeaderBrush` (TitleBar, luôn đặc), `SolidBgBrush` (cửa sổ phụ, đặc), `BorderBrush`, `TextBrush`, `MutedBrush`.
- Màu chữ tự chọn sáng/tối theo độ sáng của nền (chuẩn tương phản WCAG); màu khối và viền được tính bằng cách trộn nền với đen/trắng.
- Cửa sổ Cài đặt xem trước ngay khi chọn; chỉ ghi DB khi bấm **Lưu**. Đóng cửa sổ mà chưa Lưu thì tự trả về cài đặt cũ.

## 9. Quy ước code

- C# 12, `Nullable` bật, file-scoped namespace, namespace = `MiniDashboard.<Thư mục>`.
- MVVM: `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`; không đặt logic nghiệp vụ trong code-behind.
- Màu/brush lấy từ `DynamicResource` trong `Themes/DarkTheme.xaml`, không hard-code.
- Entity kế thừa `EntityBase`; giờ lưu DB là UTC.
- Tên `DashboardPage` (không dùng `Page`, trùng `System.Windows.Controls.Page`).

## 10. Lộ trình và trạng thái

| Giai đoạn | Nội dung | Bước Kilo | Trạng thái |
|---|---|---|---|
| 0 | Dọn repo: xóa `MainWindow` thừa, style `HeaderBtn`, khôi phục/lưu vị trí, tray, tạo window bằng code | 0001–0009 (`KILO_PHASE0.md`) | [x] |
| 0b | TitleBar: ⚙ 📌 — ☐, bỏ ✕ (thoát qua tray/taskbar), phóng to không che taskbar, TitleBar tự ẩn khi phóng to | 0009-1 đến 0009-5 (`KILO_PHASE0B.md`) | [x] |
| 1 | DB + migration, DI, `TickService`, `WidgetRegistry`, thanh tab, `PageViewModel`, widget Clock | 0010–0032 (`KILO_PHASE1.md`), sửa lệch 0032-1 (`KILO_FIX_0032-1.md`) | [x] |
| 1b | Cài đặt giao diện nền: độ trong suốt, 24 màu nền, xem trước, Lưu/Không lưu vào DB | 0032-2 đến 0032-7 (`KILO_PHASE1B.md`) | [ ] |
| 2 | SysMonitor + `Gauge`/`Sparkline` + `SystemMetricsService` | chưa viết | [ ] |
| 3 | Todo + Pomodoro + `RewardService` + sổ xu | chưa viết | [ ] |
| 4 | Pet (MVP emoji) | chưa viết | [ ] |
| 5 | Garden | chưa viết | [ ] |
| 6 | Relax, backup DB, autostart, single-instance | chưa viết | [ ] |
