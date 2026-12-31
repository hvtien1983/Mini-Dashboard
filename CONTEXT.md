# Project Context

## Goal
Mini-dashboard/widget for Windows, draggable to a secondary monitor, daily use.

## Architecture
- .NET 10 WPF, MVVM with CommunityToolkit.Mvvm; local data in SQLite + EF Core (`Data/`)
- Folders: Core, Data, Models, ViewModels, Views, Services, Controls, Widgets, Helpers, Themes, Resources
- DPI-aware PerMonitorV2 via app.manifest
- A widget = `IWidgetDefinition` + `WidgetViewModelBase` + View (ViewModel-first `DataTemplate` in `Resources/WidgetTemplates.xaml`)
- Full design and roadmap: `ARCHITECTURE.md`

## MainWindow (Dashboard)
- 360x540 default, resizable from all edges; borderless, custom TitleBar: Settings, Pin, Minimize to tray, Maximize/Restore. No close button
- Body is always the **Board** layout. Pane mode is disabled (code kept); a stored `pane` value counts as `board`
- App starts hidden in the tray; single instance (`Helpers/SingleInstance`); tray menu: Show/Hide, Return all to Dashboard, Settings, Exit

## Board layout
- `MasonryPanel` + `WidgetCardView` + `BoardViewModel`/`BoardCardViewModel`; widgets load one by one
- Layout is JSON in `board.layout`, widget settings in `board.widgetSettings`
- Reorder only on drop (placeholder while dragging); use `Cards.Move`, never Remove+Insert
- The `IsInCard` trigger must set both `Margin="0"` and `Padding="0"`

## Desktop widgets
- Card title right-click → send to desktop; window right-click → return. The same ViewModel is reused, the card stays in `Cards` with `IsOnDesktop`
- `DesktopHostService`, `DesktopWidgetWindow`, `Helpers/DesktopPin` (bottom-most window), `Helpers/ScreenBounds`
- Position/size saved in `BoardLayoutItem`; `PrepareShutdown()` keeps state on exit (WPF closes windows before `OnExit`)
- `DesktopHostService` must not resolve `MainViewModel` from DI during startup (infinite recursion)
- Resize: transparent bottom-right grip. Win+D hides them

## Liquid Glass (desktop only)
- Simulated from the wallpaper: `WallpaperService` (shared, polls every 2s), `GlassLens` (refraction in C#), `GlassBackdrop` (layers, local brush override: white text + theme accent)
- Keys: `desktop.glass`, `desktop.glassOff`, `desktop.glassClarity` (1-5), `desktop.glassPanel` (1-5), `desktop.glassFrame` (10-30)

## WindowStateService
- Saves Left/Top/Width/Height/Topmost to settings.json in AppData (normal bounds, via RestoreBounds)
- Restores on startup; bounds check falls back to primary screen center

## Theme & SettingsWindow
- 10 presets in `Models/ThemePreset.cs`: Carbon Ice, Deep Ocean, Pine Grove, Ember Roast, Plum Neon (dark); Glacier Blue, Jade Mist, Honey Linen, Rose Clay, Iris Veil (light)
- The Dashboard is opaque (opacity slider hidden, `ApplyTheme` uses 100%) and follows the app theme, not the Windows theme
- `ThemeService.ApplyTheme` creates new brushes in `Application.Current.Resources`
- Settings: theme has live preview with Save/Cancel; the desktop section (`DesktopSettingsViewModel`: auto start, Liquid Glass, 3 sliders) applies immediately
- Hidden: opacity, layout mode, split, screen orientation (the saved orientation still sets the minimum size)

## Widget settings
- A widget registers its inputs in `Definition.Inputs` (`Core/Settings/WidgetInput`: Text, Number, YesNo, List, Color; `.AsHidden()` for internal state); values are read/changed via `Settings.GetXxx`/`Set` on the ViewModel, changes arrive in `OnSettingChanged`
- `Views/WidgetSettingsWindow` is generated from those inputs, applies immediately; opened from ⚙ on the card or the right-click menu (Board and desktop)
- Old saved formats are converted in `Definition.MigrateSettings`. Rules: `docs/WIDGET_GUIDE.md` section 4b

## Widgets
Implemented:
1. **Clock** - kiểu số hoặc kiểu kim (`Controls/AnalogClockControl`), nút 🕒 ở góc trên phải hiện khi rê chuột, mặt đồng hồ, 12/24 giờ và giây chỉnh trong cửa sổ cài đặt; FillPane
2. **KoiPond** - koi pond animation, "Vui vẻ" (mood) percentage, feed button; borders/text follow `DynamicResource`, pond background stays dark on every theme
3. **GmailInbox** - read-only Gmail inbox (details below)
4. **Weather** (`Widgets/Weather/`): Open-Meteo, chọn 1 trong 34 tỉnh/thành (`WeatherCities`), làm mới theo chu kỳ trong cài đặt (mặc định 15 phút) khi đang hiện, có chờ 1 phút sau lỗi; FillPane; icon và nhiệt độ dùng `AccentBrush`
5. **SysMonitor** (`Widgets/SysMonitor/`): CPU gauge + mạng ↓/↑, ring RAM/Disk, sparkline 60s, top process theo RAM; FillPane; HighCpuMessage.

6. **YouTubeAudio** (`Widgets/YouTubeAudio/`): phát âm thanh từ link YouTube; FillPane

7. **LunarCalendar** (`Widgets/LunarCalendar/`): 3 trang trượt ngang bằng `Controls/PageSlider`: tờ lịch, lịch tháng (bấm ngày xem chi tiết), ngày tự thêm; FillPane
   - `LunarMath`: âm lịch Việt Nam theo UTC+7 (Hồ Ngọc Đức). Không thay bằng `ChineseLunisolarCalendar` (UTC+8, lệch Tết các năm 1968, 1985, 2007, 2030...)
   - `AlmanacDay` (can chi, trực, tiết khí), `VietHolidays`, `FolkVerses`: dữ liệu tĩnh trong code. Phần hoàng đạo đã ẩn.
   - Tờ lịch gộp ngày lễ và ngày tự thêm sau hôm nay vào mục "Ngày lễ sắp tới". Mùng 2 và mùng 3 Tết chỉ ẩn trong mục này. Số dòng chỉnh từ 1 đến 15, mặc định 5. Nếu các dòng đầu chưa có ngày tự thêm, mục này hiện thêm ngày tự thêm gần nhất ở cuối.
   - Ngày tự thêm: bảng `PersonalDays` qua `PersonalDayStore`, còn nguyên khi gỡ thẻ. Lặp hằng năm; tháng thiếu ngày thì lấy ngày cuối tháng, tháng nhuận không tính (`PersonalDayRules`)

8. **AiQuota** (`Widgets/AiQuota/`): hạn mức gói thuê bao của Claude và Codex (khung 5 giờ, khung tuần, giờ làm mới); FillPane
   - Hỏi CLI đã đăng nhập sẵn qua stdin/stdout (`QuotaCli`), không gọi model, không đọc token: `claude.exe` với control request `get_usage` (không có trong tài liệu công khai, có thể đổi theo phiên bản), `codex app-server` với `account/rateLimits/read`
   - Tìm `claude.exe` trong PATH, `~/.local/bin`, rồi bản đi kèm app Claude desktop (`%LocalAppData%\Claude-Data`)
   - Mỗi AI tải riêng, mặc định 5 phút một lần khi đang hiện; ẩn hoặc gỡ widget là tắt CLI đang chạy

9. **Launcher** (`Widgets/Launcher/`) — Mở nhanh, FillPane, một thẻ. Kéo thả để thêm hoặc sắp xếp nút, bấm để mở, chuột phải để sửa hoặc xoá. Nút ▶ khởi chạy từng mục theo thứ tự, không chờ lệnh ẩn kết thúc. Lỗi đến muộn được nối vào thông báo hiện có. Cài đặt `iconsize` và `showlabels`.
   - `LauncherStore` lưu nhóm và nút ở `AppSettings` (`launcher.data`, JSON phiên bản 1). Dữ liệu lỗi được sao lưu nguyên văn vào `launcher.data.bak`. Nếu không đọc hoặc sao lưu được, hoặc gặp phiên bản chưa hỗ trợ, widget khoá chỉnh sửa.
   - `LauncherDropParser` đọc dữ liệu kéo ngay khi thả. `ShellInterop` lấy icon, giải shortcut và liệt kê ứng dụng trên luồng STA nền. Mỗi lần mở trong `LauncherRunner` có luồng STA riêng. Gỡ widget dừng theo dõi mã thoát, giữ tiến trình đã mở. Thư mục mở qua Explorer. Lệnh dùng thư mục người dùng nếu để trống và từ chối đường dẫn UNC.
   - `LauncherPlacement` tính cả vị trí chèn và vạch thả. Vùng trống dưới cùng thuộc nhóm cuối. Hoàn tác xoá nút trong 10 giây tính từ lúc xoá bằng `TimeProvider`, hết hạn theo `OnTick`. Danh sách ứng dụng được làm mới khi mở trang chọn. Icon lỗi được thử lại khi hiện lại widget.
10. **GitHubWatch** (`Widgets/GitHubWatch/`): PR chờ merge, build và thông báo khay qua `INotificationService`. Git Credential Manager cấp token chỉ giữ trong bộ nhớ. `github.watch` lưu username, tối đa 30 repo và mốc báo tin. `Definition.Create` gọi `StartWatching` vì ứng dụng khởi động ẩn. Xem ngoại lệ chạy nền trong WIDGET_GUIDE mục 11.
11. **Clipboard** (`Widgets/Clipboard/`, namespace `MiniDashboard.Widgets.ClipboardHistory`) theo dõi chữ và ảnh cả khi ở khay, từ `Definition.Create` đến `OnDispose`. Pane cũ không tạo monitor. Tạm dừng được nhớ theo thẻ, tiếp tục chỉ lấy lần copy mới.
   - `ClipboardStore` lưu riêng trong `AppPaths.DataDir\clipboard`, DPAPI CurrentUser. Gỡ thẻ giữ dữ liệu. Tắt nhớ lịch sử để chỉ lưu mục ghim. Không ghi nội dung vào log hoặc settings.
   - Kiểm tra riêng bằng ClipboardCheck với dữ liệu giả, thư mục tạm và window station riêng cho Win32.

Planned: Todo, Pomodoro, Pet, Garden, Relax (see `ARCHITECTURE.md`, section 7 and 10).

## GmailInbox widget
- Google OAuth (Desktop app client), scope `gmail.readonly`
- `Resources/credentials.json` is the OAuth client file: copied to output via `CopyToOutputDirectory`, listed in `.gitignore`, never commit it
- Token stored as files in `%LocalAppData%\MiniDashboard\gmail-token`
- Auto sign-in with the saved token (`TrySilentSignInAsync`); the Sign in button shows only when auto sign-in fails; an expired or revoked token is deleted
- Mailbox/label picker: real labels from Gmail (`IGmailLabelSource`); if they cannot be read, default to INBOX and hide the row
- Unread mail: dot before the sender and bold text. Clicking a mail opens it in Gmail on the web
- Skip Spam and New-mail banner are settings that default to on
- Polls every `PollIntervalSeconds` (min 15s), only while the widget is shown
- Google Cloud app in Testing mode: refresh token expires in about 7 days, so sign in again

## Conventions
- Colors/brushes come from `DynamicResource` keys: `BgBrush`, `SurfaceBrush`, `HeaderBrush`, `SolidBgBrush`, `AccentBrush`, `TextBrush`, `MutedBrush`, `BorderBrush`; no hard-coded colors
- C# 14, `Nullable` on, file-scoped namespaces, namespace = `MiniDashboard.<Folder>`
- No business logic in code-behind
- Save source files as UTF-8 with BOM; never write them with PowerShell `Set-Content`/`Out-File`
- Quy tắc tạo widget và danh sách style/control dùng chung: xem `WIDGET_GUIDE.md`

## NuGet
See `MiniDashboard.csproj` for exact versions. Main packages:
- CommunityToolkit.Mvvm
- Hardcodet.NotifyIcon.Wpf
- Microsoft.EntityFrameworkCore.Sqlite
- Google.Apis.Gmail.v1
