# Mini Dashboard — Kiến trúc

> Tài liệu thiết kế. Trạng thái triển khai: xem mục 10. Ngữ cảnh ngắn gọn: xem `CONTEXT.md`.

## 1. Mục tiêu và phạm vi

Widget/dashboard nhỏ cho Windows (mặc định 360×540, resize được), kéo sang màn hình phụ, chạy cả ngày.

- Nền tảng: .NET 10 WPF, MVVM với CommunityToolkit.Mvvm, DPI PerMonitorV2, 10 theme preset (Dark/Light). Widget nằm trên Board hoặc ra desktop với giao diện Liquid Glass.
- Mục tiêu vận hành: nhẹ khi rảnh (CPU gần 0%), mở nhanh, dữ liệu lưu local.
- Ngoài phạm vi hiện tại: tài khoản người dùng của app, cloud, đồng bộ. Đăng nhập Google chỉ phục vụ widget Gmail và chỉ có quyền đọc.

## 2. Khái niệm

| Khái niệm | Ý nghĩa |
|---|---|
| **Pane** (`PaneView`) | **Đã tắt** (code còn giữ). Bố cục 1 hoặc 2 ô trước đây. |
| **Board** (`BoardLayoutView`) | Bố cục duy nhất của Dashboard: các thẻ widget (`WidgetCardView`) xếp theo cột (`MasonryPanel`). Xem mục 8b. |
| **Widget trên Desktop** | Thẻ Board được đưa ra cửa sổ riêng. Xem mục 8c, 8d. |
| **Page** (`DashboardPage`) | Một tab. Có tiêu đề, icon, thứ tự. Chứa nhiều widget. |
| **Widget definition** (`IWidgetDefinition`) | Loại widget, đăng ký trong code (vd `clock`, `sysmon`, `pet`). |
| **Widget instance** (`WidgetInstance`) | Một widget cụ thể nằm trong một Page, lưu trong DB cùng `SettingsJson`. Một loại có thể có nhiều instance (vd 2 đồng hồ khác múi giờ). |
| **Service dùng chung** | Tick, số liệu hệ thống, thưởng/xu, tray, trạng thái cửa sổ, theme. |

Giao diện hiện tại không có thanh tab. Mô hình Page/tab ở trên là thiết kế ban đầu. Các Page mặc định theo thiết kế: **Info**, **Tasks**, **Companion** (thú cưng + vườn cây), **Relax**.

## 3. Cấu trúc thư mục

```
MiniDashboard/
├─ App.xaml(.cs)              // DI container, khởi động, tray, nạp theme đã lưu
├─ Core/                      // hợp đồng, không phụ thuộc giao diện
│  ├─ IWidgetDefinition.cs
│  ├─ WidgetViewModelBase.cs
│  └─ Messages/               // PomodoroCompleted, TodoCompleted, CoinsChanged, HighCpu...
├─ Data/                      // AppDbContext, DbInitializer, Migrations/
├─ Models/                    // entity DB (EntityBase, DashboardPage, WidgetInstance, Pet, Plant...), AppSettings, ThemePreset
├─ Services/                  // Tick, WidgetRegistry, SystemMetrics, Reward, WindowState, Tray, Backup, Theme
├─ ViewModels/                // MainViewModel, SettingsViewModel, PageViewModel...
├─ Views/                     // MainWindow, SettingsWindow
├─ Widgets/
│  ├─ Clock/  KoiPond/  GmailInbox/            // đã có
│  └─ SysMonitor/  Todo/  Pomodoro/  Pet/  Garden/  Relax/   // kế hoạch
│     (mỗi widget: XxxDefinition.cs, XxxViewModel.cs, XxxView.xaml)
├─ Controls/                  // PaneLayoutView, PaneView, PaneHints (+ IFillPaneWidget), FillPaneConverter
│                             // Board: BoardLayoutView, MasonryPanel, WidgetCardView, WidgetHost (IsInCard), LoadingSpinner
│                             // kế hoạch: Gauge, Sparkline, RingProgress, FlipDigit (Gauge/Sparkline đã có, dùng cho SysMonitor)
├─ Helpers/                   // AppPaths, IconFactory, MaximizeHook
├─ Themes/                    // DarkTheme.xaml (brush và style mặc định, ThemeService ghi đè brush lúc chạy)
├─ Resources/                 // WidgetTemplates.xaml, credentials.json (Gmail, không commit), Data/plants.json, Images/, Sounds/
├─ docs/                      // tài liệu bổ sung
└─ .kilo/  .kilocode/         // cấu hình Kilo Code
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
    IReadOnlyList<WidgetInput> Inputs { get; }      // input cài đặt widget đăng ký
    void MigrateSettings(JsonObject values);        // đổi dữ liệu phiên bản cũ
    WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance);
}

public abstract class WidgetViewModelBase : ObservableObject, IDisposable
{
    public WidgetInstance Instance { get; }
    public virtual void OnShown() { }                // tab/cửa sổ hiện: bật animation
    public virtual void OnHidden() { }               // tab ẩn/minimize: dừng hẳn
    public virtual void OnTick(DateTime nowUtc) { }  // mỗi 1 giây từ TickService
    public virtual void Dispose() { }
    public WidgetSettings Settings { get; }          // lấy/sửa giá trị input; sửa là báo host lưu DB
    protected virtual void OnSettingChanged(string name) { }
}
```

Ghép View với ViewModel bằng `DataTemplate` trong `Resources/WidgetTemplates.xaml` (ViewModel-first). Cách widget được đặt vào Pane và chế độ lấp đầy ô (FillPane): xem mục 8.

Service dùng chung:

- **TickService** — một `DispatcherTimer` 1 giây cho mọi widget, cộng "fast tick" ~30 FPS chỉ chạy khi có widget yêu cầu (kim giây mượt, animation thú cưng). Tự dừng khi cửa sổ ẩn hoặc minimize. Đây là điểm quan trọng nhất để chạy cả ngày mà không tốn CPU.
- **WidgetRegistry** — giữ danh sách `IWidgetDefinition`, tạo ViewModel từ `WidgetInstance`.
- **SystemMetricsService** — lấy mẫu CPU/RAM/Disk/Net mỗi giây một lần, chia sẻ cho mọi widget, có bộ đệm vòng 60 mẫu cho sparkline.
- **RewardService** — nghe message, ghi sổ xu và XP.
- **WindowStateService** — lưu vị trí/kích thước/Topmost vào `settings.json`.
- **TrayService** — menu khay: Hiện/Ẩn, Đưa tất cả về Dashboard, Cài đặt, Thoát; double-click mở Dashboard.
- **DesktopHostService**, **WallpaperService** — xem mục 8c, 8d.
- **ThemeService** — áp theme preset lúc chạy (độ trong suốt đang tạm tắt, xem mục 8).

## 5. Cơ sở dữ liệu local (SQLite + EF Core 10)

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
| `AppSettings` | cài đặt khóa-giá trị: theme, `board.layout`, `board.widgetSettings`, `desktop.*` (mục 8d). Khoá cũ của độ trong suốt và Pane còn giữ | Key (PK), Value, UpdatedAtUtc |
| `Pages` | các tab | Title, Icon, SortOrder |
| `WidgetInstances` | widget trong tab | PageId, WidgetKey, SortOrder, Size, SettingsJson |
| `PersonalDays` | ngày tự thêm của widget Lịch âm, lặp hằng năm | Title, Kind, IsLunar, Day, Month, Year?, Note |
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

Dữ liệu ngoài DB: token đăng nhập Gmail lưu dạng file tại `%LocalAppData%\MiniDashboard\gmail-token`, file OAuth client `Resources/credentials.json` không commit.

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

| Widget | Trạng thái | Page | Nội dung | Ghi chú kỹ thuật |
|---|---|---|---|---|
| **Clock** | Đã có | Info | Số lớn / analog / dạng chữ; 12/24h, giây, múi giờ; ngày, âm lịch | Kim giây mượt dùng fast tick, chỉ khi widget hiện |
| **GmailInbox** | Đã có | — | Hộp thư Gmail chỉ đọc: email đang đăng nhập, danh sách thư mới nhất (người gửi, tiêu đề, trích đoạn, giờ), chấm tròn và chữ đậm cho thư chưa đọc, chọn Mục/Nhãn, báo mail mới, bấm vào thư để mở trong Gmail | Xem ghi chú bên dưới; lấp đầy Pane (FillPane) |
| **KoiPond** | Đã có | — | Hồ cá koi: cá bơi, chỉ số "Vui vẻ" (%), nút Thả mồi | Viền/chữ theo `DynamicResource`, nền hồ giữ tối để cá nổi bật trên cả Dark và Light |
| **Weather** | Đã có | — | Thời tiết hiện tại, 24 giờ tới, 7 ngày; chọn tỉnh/thành | Open-Meteo không cần key; FillPane; chờ 1 phút sau lỗi |
| **SysMonitor** | Đã có | Info | Hàng trên: gauge CPU + gauge RAM; sparkline CPU/Mạng 60s; hàng dưới: ô Mạng ↓/↑ + ô tốc độ đọc Ổ đĩa; top process theo RAM | CPU: `PerformanceCounter("Processor Information", "% Processor Utility", "_Total")`; RAM: P/Invoke `GlobalMemoryStatusEx`; mạng: hiệu số `GetIPv4Statistics()`; ổ đĩa: `PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", "_Total")`; FillPane; HighCpuMessage; lần đầu thêm widget qua Board cần một nhịp "làm nóng" PerformanceCounter trước khi có số đúng |
| **LunarCalendar** | Đã có | — | Tờ lịch (can chi, ca dao, ngày lễ và ngày tự thêm sắp tới), lịch tháng có ngày lễ, danh sách ngày tự thêm (giỗ, sinh nhật, kỷ niệm) | Tính theo UTC+7; lưu `PersonalDays`; FillPane |
| **GitHubWatch** | Đã có | — | PR chờ merge và build trên GitHub.com, báo PR mới và build lỗi qua khay | Git Credential Manager, GraphQL theo lô 10 repo, mốc lưu ở `github.watch`, chạy nền tuỳ chọn, FillPane |
| **AiQuota** | Đã có | — | Phần đã dùng hoặc còn lại và giờ làm mới của Claude, Codex | Hỏi `claude.exe` và `codex app-server` qua stdin/stdout; không đọc token; FillPane |
| **Launcher** | Đã có | — | Mở nhanh ứng dụng, file, thư mục, link và lệnh. Kéo thả để thêm, sắp xếp và chuyển nhóm | FillPane, một thẻ. `LauncherStore` lưu JSON v1 trong `AppSettings` (`launcher.data`). `ShellInterop` dùng hàng đợi STA. `LauncherRunner` tạo một STA nền mỗi lần mở, trả kết quả khởi chạy và tác vụ theo dõi riêng cho lệnh ẩn |
| **Clipboard** | Đã có | — | Chữ và ảnh, tìm không dấu, ghim có tên, hoàn tác 10 giây, tạm dừng | FillPane, một thẻ. Luồng STA với HWND_MESSAGE và WM_CLIPBOARDUPDATE chạy cả khi ẩn. Kiểm tra nhãn riêng tư trước khi đọc. Giải mã tuần tự sau CloseClipboard, so SHA-256 trên điểm ảnh BGRA. Kho riêng `clipboard/items.dat` và `<guid>.img` mã hoá DPAPI CurrentUser, thay file nguyên tử. Tắt lưu lịch sử vẫn lưu ghim. |
| **Todo** | Kế hoạch | Tasks | Thêm/hoàn thành/xóa/sắp xếp việc | Lưu `TodoItems` |
| **Pomodoro** | Kế hoạch | Tasks | Hẹn giờ tập trung, nghỉ ngắn/dài | Lưu `PomodoroSessions`, phát message |
| **Pet** | Kế hoạch | Companion | 4 chỉ số, hành động: ăn, chơi, ngủ, tắm, vuốt ve; tiến hóa theo XP (Trứng → Con → Lớn → Trưởng thành) | Máy trạng thái `Idle/Happy/Hungry/Sleepy/Sleeping/Sad/Eating`; MVP bằng emoji + Storyboard, sau nâng lên sprite sheet; báo đói qua tray balloon |
| **Garden** | Kế hoạch | Companion | 3 ô đất; Hạt → Mầm → Cây con → Ra hoa → Quả; thu hoạch ra xu/hạt | Lớn theo thời gian thực + cần tưới; mỗi Pomodoro xong tăng tốc |
| **Relax** | Kế hoạch | Relax | Trình phát nhạc, 2048/Snake, thở 4-7-8 | NAudio cho âm thanh; lưu `GameScores` |

Ý khác, nhỏ và dễ: thời tiết (Open-Meteo, không cần key), nhắc uống nước/nghỉ mắt, đếm ngược sự kiện, habit tracker có chuỗi ngày, ghi chú nhanh.

**Ghi chú widget GmailInbox** (`Widgets/GmailInbox/`)

- Thư viện `Google.Apis.Gmail.v1`, scope `gmail.readonly`: không sửa hay xóa thư; trạng thái đã đọc chỉ là hiển thị cục bộ.
- OAuth client loại Desktop app: `Resources/credentials.json` (copy ra thư mục output bằng `CopyToOutputDirectory`, nằm trong `.gitignore`). Token lưu file tại `%LocalAppData%\MiniDashboard\gmail-token`.
- `IGmailAuthService` / `GmailOAuthService`: `TrySilentSignInAsync` đăng nhập âm thầm khi đã có token (không mở trình duyệt). Token hết hạn hoặc bị thu hồi thì bị xóa để lần Đăng nhập sau mở lại trình duyệt. Nút Đăng nhập chỉ hiện khi tự đăng nhập thất bại.
- `IGmailFeedSource` (`GmailApiFeedSource`) tải danh sách thư; `IGmailLabelSource` lấy nhãn thật (INBOX, UNREAD, IMPORTANT, STARRED và nhãn người dùng). Lấy được thì hiện ô Mục/Nhãn, không được thì mặc định INBOX và ẩn ô này.
- Thư chưa đọc: chấm tròn trước tên người gửi và chữ đậm. Bấm vào thư mở `https://mail.google.com/mail/?authuser=<email>#all/<messageId>` bằng trình duyệt mặc định.
- "Bỏ qua Spam" và "Báo mail mới" là cài đặt mặc định bật, không có giao diện.
- Poll mỗi `PollIntervalSeconds` (tối thiểu 15 giây), chỉ khi widget đang hiện.
- App Google Cloud ở chế độ Testing: refresh token hết hạn sau khoảng 7 ngày, cần đăng nhập lại.

## 8. Giao diện, hiệu năng và vận hành

**Hiệu năng và vận hành**

- Một timer dùng chung; timer và animation **dừng** khi cửa sổ ẩn, minimize, hoặc widget không hiển thị.
- Chỉ widget đang hiển thị làm việc trong `OnTick` (cờ bật bởi `OnShown`, tắt bởi `OnHidden`); vd Gmail chỉ poll khi đang hiện.
- Ghi DB debounce; không ghi mỗi giây.
- Backup DB mỗi tuần, giữ 5 bản; có nút xuất JSON.
- Chỉ chạy một bản (`Helpers/SingleInstance`): mở lần hai thì bản đang chạy hiện Dashboard. Khởi động cùng Windows (`Helpers/AutoStart`, khoá Run) bật trong Cài đặt.
- App khởi động nền ở tray, không hiện Dashboard (`EnsureHandle`).
- Thu nhỏ = `Hide()` và luôn có tray icon để mở lại.

**TitleBar** (cửa sổ `WindowStyle=None`, tự vẽ):

- Các nút từ trái sang phải: **⚙ Cài đặt · 📌 Ghim · — Thu nhỏ (xuống tray) · ☐/❐ Phóng to/Khôi phục**. Không có nút ✕: chỉ thoát qua tray (**Thoát**), chuột phải icon taskbar (khi cửa sổ đang hiện) hoặc Alt+F4.
- ⚙ mở `SettingsWindow` (nội dung: xem phần Theme bên dưới).
- Phóng to dùng hook `WM_GETMINMAXINFO` (`Helpers/MaximizeHook.cs`) để nằm trong vùng làm việc, không che taskbar. Khi phóng to thì bỏ bo góc.
- Khi phóng to, TitleBar tự ẩn: nó là lớp phủ cao 36px, `HeaderRow` co về 0, và một "vùng nóng" 4px ở mép trên làm TitleBar hiện ra khi rê chuột (ẩn lại sau 0,5 giây rời chuột).
- Double-click TitleBar để phóng to/khôi phục; đang phóng to thì không kéo cửa sổ.
- `settings.json` luôn lưu cỡ và vị trí **thường** (qua `RestoreBounds`); app luôn khởi động ở cỡ thường.

**Bố cục Pane — đã tắt, giữ lại để tham khảo** (`Controls/PaneLayoutView.xaml`, `Controls/PaneView.xaml`):

- `PaneLayoutView` gồm `PaneA`, `Splitter` (`GridSplitter`, style `PaneSplitter`, `ResizeBehavior=PreviousAndNext`) và `PaneB`. Splitter và `PaneB` chỉ hiện khi bật "Chia đôi cửa sổ"; chia dọc hay ngang theo cài đặt "Hướng màn hình".
- `PaneView` gồm vùng hiển thị widget và ComboBox chọn widget (style `PaneComboBox`) đè lên góc dưới trái. ComboBox chỉ hiện khi rê chuột vào ô hoặc khi đang mở danh sách.
- Mặc định widget nằm trong `Viewbox` (Uniform) ở kích thước thiết kế `DesignWidth × DesignHeight`, nên thu/phóng theo ô; khung ngoài có margin và nền `SurfaceBrush` bo góc.
- Chế độ **FillPane**: widget lấp đầy ô ở tỉ lệ 1 (không thu/phóng), bỏ margin, nền trong suốt, không bo góc. `FillPaneConverter` đọc cờ từ `Widget` của Pane; bật bằng một trong hai cách:
  1. Thêm `ctl:PaneHints.FillPane="True"` vào `UserControl` gốc của View (`xmlns:ctl="clr-namespace:MiniDashboard.Controls"`).
  2. Cho ViewModel của widget implement `IFillPaneWidget` (interface rỗng, khai báo trong `Controls/PaneHints.cs`).
- View ở chế độ FillPane không đặt `Width`/`Height` cứng, chỉ dùng `MinWidth`/`MinHeight`. GmailInbox đang dùng cả hai cách.

**Theme** (`Models/ThemePreset.cs`, `Services/ThemeService.cs`):

- `ThemePreset(Id, Name, IsDark, BaseBg, Surface, Header, SolidBg, Accent, Text, Muted, Border)` và `ThemePresets.All` gồm 10 preset: Carbon Ice, Deep Ocean, Pine Grove, Ember Roast, Plum Neon (tối); Glacier Blue, Jade Mist, Honey Linen, Rose Clay, Iris Veil (sáng). Id và mã màu: xem `Models/ThemePreset.cs`.


- `AppSettings` lưu `ThemeId` và `BgOpacity`; độ trong suốt đang tạm tắt, `ApplyTheme` luôn dùng 100%. Dashboard dùng theme chọn trong app, không theo theme Windows.
- `ThemeService.ApplyTheme(themeId, opacityPercent)` tạo `SolidColorBrush` mới (tránh ghi đè brush đã bị `IsFrozen`) rồi gán vào `Application.Current.Resources`. Mọi cửa sổ dùng `{DynamicResource}` nên đổi ngay:
  - `BgBrush`, `SurfaceBrush`: kênh Alpha theo `opacityPercent`.
  - `HeaderBrush` (TitleBar), `SolidBgBrush` (cửa sổ phụ): luôn đặc.
  - `AccentBrush`, `TextBrush`, `MutedBrush`, `BorderBrush`: lấy trực tiếp từ preset.

**SettingsWindow** (`Views/SettingsWindow.xaml`, `ViewModels/SettingsViewModel.cs`):

- Theme: xem trước trực tiếp, chỉ ghi DB khi bấm **Lưu**. Mục "Widget trên desktop" (khởi động cùng Windows, Liquid Glass và 3 thanh chỉnh, `DesktopSettingsViewModel`) áp dụng ngay.
- Khung giống `MainWindow`: `WindowStyle=None`, `AllowsTransparency=True`, `Background=Transparent`, nền/viền theo `{DynamicResource}`, TitleBar cao 36px dùng `HeaderBrush`, kéo bằng `DragMove()`, nút đóng ✕ dùng style `HeaderBtn`.
- Danh sách theme xếp lưới 2 cột, mỗi ô có 3 chấm màu và tên.
- Mục "Hướng màn hình", "Bố cục", "Chia đôi cửa sổ" và độ trong suốt đang ẩn. Giá trị hướng đã lưu vẫn quyết định cỡ tối thiểu của Dashboard.

**WidgetSettingsWindow** (`Views/WidgetSettingsWindow.xaml`, `ViewModels/WidgetSettingsViewModel.cs`): cửa sổ cài đặt riêng của từng thẻ, dựng tự động từ `Definition.Inputs`, áp dụng ngay, tự đóng khi widget bị gỡ. Luật đăng ký input: `WIDGET_GUIDE.md` mục 4b.

## 8b. Board (bố cục kiểu Pinterest)

Board là bố cục duy nhất: `LayoutMode` luôn hiểu là `board` (kể cả giá trị `pane` cũ trong DB).

**Dựng view theo chế độ**

`MainWindow.xaml`: phần thân là `ContentControl` với hai `DataTemplate` (một cho `LayoutViewModel` → `PaneLayoutView`, một cho `BoardViewModel` → `BoardLayoutView`), `Content` đổi theo `MainViewModel.IsBoardMode`. Bắt buộc **chỉ tạo view của chế độ đang chọn** (không dùng `Visibility="Collapsed"` để ẩn chế độ kia), vì chỉ việc thật sự gỡ bỏ view khỏi cây trực quan mới khiến widget bên trong nhận `Unloaded` → `OnHidden` và dừng hẳn animation/polling. Vào Board gọi `BoardViewModel.Load()` + `LoadWidgetsAsync()`; rời Board gọi `BoardViewModel.Dispose()`; logic này nằm trong `MainViewModel` (theo đổi `IsBoardMode`), không trong code-behind.

**MasonryPanel** (`Controls/MasonryPanel.cs`)

`Panel` tự viết (không dùng thư viện ngoài): số cột = bề rộng khả dụng chia `MinColumnWidth` (có `Gap` giữa các cột), mỗi thẻ đo (`MeasureOverride`) rồi xếp vào cột có đáy thấp nhất hiện tại; attached property `MasonryPanel.ColumnSpan` cho thẻ giãn nhiều cột. `HitTestInsertIndex(pointInPanel, draggedIndex)` dùng chung thuật toán để tìm vị trí chèn khi kéo thả.

**WidgetCardView** (`Controls/WidgetCardView.xaml(.cs)`)

Khung một thẻ: tay nắm "⋮⋮" (kéo thả), tiêu đề, nút ✕ nhỏ (style `CardCloseBtn`) phát `RemoveRequested`, nội dung widget hiển thị qua `DataTemplate` của `Resources/WidgetTemplates.xaml` (widget FillPane lấp đầy đúng cách `PaneView` đang làm, widget không-FillPane nằm trong `Viewbox` theo `DesignWidth/DesignHeight`). `Height` của thẻ dùng `MinHeight` chứ không phải `Height` cố định, để `MasonryPanel` có thể cho thẻ cao hơn `CardHeight` khi nội dung widget (qua `MinHeight` riêng của chính nó) đòi hỏi. `Loaded` → `Widget.OnShown()`, `Unloaded` → `Widget.OnHidden()`, luôn kiểm tra `Widget != null && !Widget.IsDisposed` trước khi gọi.

Vùng kéo đổi cỡ `ResizeStrip` nằm đè lên 8px cuối cùng của thẻ (`VerticalAlignment="Bottom"`, `Panel.ZIndex` cao, không có `RowDefinition` riêng) — nếu đặt nó vào một hàng Grid riêng, hàng đó sẽ luôn chiếm chỗ layout và để lại một dải trống cố định dưới mọi thẻ dù nền trong suốt.

**BoardViewModel / BoardCardViewModel**

- `ObservableCollection<BoardCardViewModel> Cards`; mỗi thẻ có `WidgetKey`, `CardHeight`, `ColumnSpan`, `IsPlaceholder`, `IsBeingDragged`, và `Widget` (null khi còn đang tải — hiện `LoadingSpinner` thay chỗ).
- Nạp từng widget sau khi cửa sổ đã hiện (`LoadWidgetsAsync`, `Dispatcher.Yield` giữa mỗi widget) để cửa sổ hiện ngay thay vì đợi toàn bộ widget khởi tạo xong mới vẽ (SysMonitor và Gmail có thể mất một nhịp để "làm nóng" PerformanceCounter / đăng nhập ngầm).
- `MoveCard(cardId, newIndex)`: dùng đúng `Cards.Move(oldIndex, newIndex)`. **Không bao giờ** `RemoveAt` + `Insert` (hay `Remove` + `Add`): WPF coi đó là xoá-rồi-thêm, huỷ `ContentPresenter` cũ (chạy lại `OnHidden`/`OnShown` của widget, tốn tài nguyên, có thể làm widget bị tạo lại liên tục nếu gọi nhiều lần).
- `AddWidget(def)` / `RemoveCard(card)`: thêm/gỡ đúng một thẻ, cập nhật `AvailableWidgets` (danh sách định nghĩa chưa có mặt trên Board, trừ khi `AllowMultiple=true`).
- Lưu bố cục: danh sách `BoardLayoutItem(Id, WidgetKey, CardHeight, ColumnSpan)` dạng JSON trong một khoá `AppSettings` (`BoardLayout`), ghi debounce ~500ms, ghi ngay lúc `Dispose()` nếu còn thay đổi chưa lưu. Đọc lại lúc `Load()`; khoá widget không còn đăng ký thì bỏ qua mục đó, không tự thêm gì ngoài danh sách đã lưu.

**Kéo thả sắp xếp**

Mô hình "chỉ xếp lại lúc thả" (không live-reorder): trong lúc giữ chuột kéo tay nắm, các thẻ khác đứng yên hoàn toàn; chỉ một bản sao mờ (ghost) theo chuột và một khung placeholder viền đứt (một `BoardCardViewModel` giả, `IsPlaceholder=true`, không phải widget thật, nên không tốn công tạo/huỷ) cho biết trước vị trí sẽ chèn, đẩy các thẻ khác dồn chỗ ngay trong lúc kéo. Thả chuột (`DragEnded`) mới tính vị trí chèn cuối cùng và gọi `MoveCard` đúng một lần; placeholder bị gỡ, thẻ thật trở lại bình thường.

Hai điểm dễ sai khi tự viết kiểu kéo thả này (đã gặp thật, ghi lại để không lặp lại):
- Tay nắm giữ `Mouse Capture` trong suốt quá trình kéo (`CaptureMouse()` phải gọi **ngay** trong `MouseLeftButtonDown`, không đợi tới khi vượt ngưỡng kéo — nếu không `MouseMove` rời tay nắm trước khi ngưỡng đạt được, kéo không bao giờ bắt đầu).
- Muốn ẩn thẻ thật đang bị kéo đi (nhường chỗ cho ghost + placeholder): dùng `Opacity=0` + `IsHitTestVisible=False`, **tuyệt đối không** `Visibility=Collapsed`/`Hidden` — tay nắm đang giữ Capture nằm bên trong chính thẻ đó, Collapsed sẽ gỡ nó khỏi cây trực quan và WPF tự động huỷ Mouse Capture ngay lập tức, khiến thao tác kéo kết thúc đột ngột.
- Tính toạ độ chuột để tìm vị trí chèn (`HitTestInsertIndex`) phải luôn lấy theo `Mouse.GetPosition(masonryPanel)` với `masonryPanel` là tham chiếu cố định (cache sẵn, không tìm lại bằng `VisualTreeHelper` mỗi lần) — tính theo phần tử đang bị kéo/capture sẽ trôi hệ quy chiếu khi phần tử đó đổi `Opacity`/`RenderTransform`.

**Đổi cỡ thẻ**

Kéo `ResizeStrip` ở cạnh dưới: chiều cao nhảy theo nấc 30px (`Math.Round(delta / 30.0) * 30`), ghi thẳng vào `CardHeight` của đúng thẻ đó trong lúc kéo (an toàn vì không đụng tới `Cards`/thứ tự, không giống kéo-thả-sắp-xếp), lưu lại khi thả chuột.

**Lớp phủ IsInCard**

Style `WidgetCard` (`Themes/PaneStyles.xaml`) có `Trigger Property="ctl:WidgetHost.IsInCard" Value="True"` (đặt bởi `WidgetCardView` trên phần tử gốc, thừa kế xuống mọi widget bên trong) để bỏ viền/bo góc/nền khi widget nằm trong thẻ Board thay vì trong Pane. Trigger này phải đặt cả `BorderThickness="0"`, `CornerRadius="0"`, `Background="Transparent"`, `Margin="0"` **và** `Padding="0"`. Thiếu dòng `Padding` sẽ để lại khoảng trắng quanh nội dung dù Margin đã về 0 — widget nào tự định nghĩa `Border.Style` riêng (không `BasedOn="{StaticResource WidgetCard}"`, như GmailInbox) phải tự khai báo đủ cả năm Setter này trong Trigger của chính nó.

## 8c. Widget trên Desktop

Mỗi widget trên Board có thể ra desktop thành cửa sổ riêng (chuột phải tiêu đề thẻ → **Đến Desktop**) và quay về (chuột phải cửa sổ → **Về Dashboard**, Alt+F4, hoặc tray **Đưa tất cả về Dashboard**).

| Thành phần | Vai trò |
|---|---|
| `Services/DesktopHostService` | Mở/đóng cửa sổ, lưu vị trí và cỡ, giữ tick khi còn widget ở desktop (`TickService.KeepAlive`) |
| `Views/DesktopWidgetWindow` | Cửa sổ không viền chứa một widget |
| `Helpers/DesktopPin` | Ghim cửa sổ xuống đáy (`HWND_BOTTOM`), ẩn khỏi Alt+Tab |
| `Helpers/ScreenBounds` | Vị trí đã lưu nằm ngoài mọi màn hình thì đưa về màn hình chính |

Luật vòng đời:

- **Dùng lại đúng ViewModel đang chạy**, không tạo mới, không Dispose khi chuyển chỗ.
- Thẻ không bị xoá khỏi `Cards`: cờ `IsOnDesktop` làm thẻ ẩn, `MasonryPanel` bỏ qua hoàn toàn.
- `IsOnDesktop`, `DesktopLeft/Top/Width/Height` nằm trong `BoardLayoutItem` (khoá `board.layout`).
- Thoát app không được coi là "Về Dashboard": `PrepareShutdown()` chạy khi cửa sổ chính bắt đầu đóng (WPF đóng mọi cửa sổ **trước** `OnExit`).
- `DesktopHostService` không xin `MainViewModel` từ DI khi đang khởi động (từng gây đệ quy vô hạn); `BoardViewModel` tự truyền tham chiếu vào.
- Resize chỉ ở góc dưới phải, tay nắm trong suốt. Dashboard vẫn resize từ mọi cạnh.
- Win+D ẩn widget cùng các app khác (hành vi hiện tại).

## 8d. Liquid Glass

Chỉ áp dụng cho widget trên desktop. Kính được **giả lập từ hình nền**: không thấy icon hay cửa sổ khác phía sau, không khớp với hình nền động.

| Thành phần | Vai trò |
|---|---|
| `Helpers/WallpaperService` | Đọc hình nền (`IDesktopWallpaper`), làm mờ, dùng chung cho mọi cửa sổ; kiểm tra thay đổi mỗi 2 giây khi có widget bật kính |
| `Helpers/GlassLens` | Khúc xạ ở mép, tách màu, viền bắt sáng (tính bằng C#, không shader); bán kính góc `OuterRadius` |
| `Helpers/GlassBackdrop` | Ghép các lớp kính vào cửa sổ, ghi đè brush cục bộ (chữ trắng + màu nhấn theme) |

Lớp từ dưới lên: ảnh khúc xạ → lớp phủ → tấm nền tối đỡ nội dung → viền sáng → nội dung widget.

| Khoá `AppSettings` | Ý nghĩa | Mặc định |
|---|---|---|
| `desktop.glass` | Công tắc chung (`0` là tắt) | bật |
| `desktop.glassOff` | Id các widget tắt riêng | rỗng |
| `desktop.glassClarity` | Độ trong lớp kính, 1 đến 5 | 3 |
| `desktop.glassPanel` | Độ đậm nền nội dung, 1 đến 5 | 3 |
| `desktop.glassFrame` | Bề rộng viền kính, 10 đến 30 | 16 |

## 9. Quy ước code

- C# 14, `Nullable` bật, file-scoped namespace, namespace = `MiniDashboard.<Thư mục>`.
- MVVM: `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`; không đặt logic nghiệp vụ trong code-behind.
- Màu/brush lấy từ `DynamicResource` (khóa `BgBrush`, `SurfaceBrush`, `HeaderBrush`, `SolidBgBrush`, `AccentBrush`, `TextBrush`, `MutedBrush`, `BorderBrush`; định nghĩa mặc định ở `Themes/DarkTheme.xaml`, `ThemeService` ghi đè lúc chạy), không hard-code.
- Widget lấp đầy thẻ: dùng `PaneHints.FillPane` và `IFillPaneWidget`, không đặt `Width`/`Height` cứng. Luật để chạy đúng trên desktop: `WIDGET_GUIDE.md` mục 6b.
- Không commit thông tin bí mật: `Resources/credentials.json`, token Gmail.
- Entity kế thừa `EntityBase`; giờ lưu DB là UTC.
- Tên `DashboardPage` (không dùng `Page`, trùng `System.Windows.Controls.Page`).

## 10. Lộ trình và trạng thái

| Giai đoạn | Nội dung | Bước Kilo | Trạng thái |
|---|---|---|---|
| 0 | Dọn repo: xóa `MainWindow` thừa, style `HeaderBtn`, khôi phục/lưu vị trí, tray, tạo window bằng code | 0001–0009 (`KILO_PHASE0.md`) | [x] |
| 0b | TitleBar: ⚙ 📌 — ☐, bỏ ✕ (thoát qua tray/taskbar), phóng to không che taskbar, TitleBar tự ẩn khi phóng to | 0009-1 đến 0009-5 (`KILO_PHASE0B.md`) | [x] |
| 1 | DB + migration, DI, `TickService`, `WidgetRegistry`, thanh tab, `PageViewModel`, widget Clock | 0010–0032 (`KILO_PHASE1.md`), sửa lệch 0032-1 (`KILO_FIX_0032-1.md`) | [x] |
| 1b | Cài đặt giao diện: độ trong suốt, xem trước, Lưu/Hủy. Đã nâng cấp từ 24 màu nền thành 8 theme preset (5 Dark + 3 Light) | 0032-2 đến 0032-7 (`KILO_PHASE1B.md`); nâng cấp bằng Gemini + Kilo | [x] |
| 1c | Bố cục Pane (1–2 ô, chia dọc/ngang, chọn widget bằng ComboBox), `SettingsWindow` đầy đủ, widget KoiPond | — | [x] |
| 1d | Widget GmailInbox: OAuth chỉ đọc, tự đăng nhập, nhãn thật, bấm mở thư, chấm thư chưa đọc, lấp đầy Pane | — | [x] |
| 1e | Widget Weather, Clock kiểu kim, bộ style dùng chung (`WidgetBtn`, `WidgetComboBox`, `ThinScrollBar`, `WidgetCard`) | — | [x] |
| 1f | Widget SysMonitor + `Gauge`/`Sparkline` + `SystemMetricsService`; bố cục CPU+RAM hàng trên, Mạng+tốc độ đọc Ổ đĩa hàng dưới | — | [x] |
| 1g | Chế độ Board: `LayoutMode` (pane/board) trong Cài đặt, `MasonryPanel`, `WidgetCardView`, `BoardLayoutView`/`BoardViewModel`; nạp widget tuần tự (loading spinner); thêm/gỡ widget (nút "+" nổi); kéo thả sắp xếp (mô hình chỉ xếp lại lúc thả, placeholder viền đứt); đổi cỡ thẻ (kéo cạnh dưới, nấc 30px); lưu bố cục trong `AppSettings.BoardLayout`. Xem mục 8b | B-1 đến B-7 (không có file KILO_PHASE riêng, từng bước gửi trực tiếp) | [x] |
| 1h | Bỏ Pane, chỉ còn Board; tạm tắt độ trong suốt | T-1, T-2 | [x] |
| 1i | Widget trên Desktop: chuyển qua lại, lưu vị trí/cỡ | D-1 đến D-4 | [x] |
| 1j | Liquid Glass, khởi động nền ở tray, một bản duy nhất, tự khởi động, mục Cài đặt mới | D-5 trở đi | [x] |
| 1k | Hệ thống cài đặt widget: đăng ký input trong Definition, cửa sổ cài đặt dùng chung | — | [x] |
| 1l | Widget Lịch âm + `PageSlider` | — | [x] |
| 1m | Widget Hạn mức AI + style `WidgetProgress` | — | [x] |
| 2 | Todo + Pomodoro + `RewardService` + sổ xu | chưa viết | [ ] |
| 3 | Pet (MVP emoji) | chưa viết | [ ] |
| 4 | Garden | chưa viết | [ ] |
| 5 | Relax, backup DB | chưa viết | [ ] |
