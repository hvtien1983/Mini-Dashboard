# Project Context

## Goal
Mini-dashboard/widget for Windows, draggable to a secondary monitor, daily use.

## Architecture
- .NET 10 WPF, MVVM with CommunityToolkit.Mvvm; local data in SQLite + EF Core (`Data/`)
- Folders: Core, Data, Models, ViewModels, Views, Services, Controls, Widgets, Helpers, Themes, Resources
- DPI-aware PerMonitorV2 via app.manifest
- A widget = `IWidgetDefinition` + `WidgetViewModelBase` + View (ViewModel-first `DataTemplate` in `Resources/WidgetTemplates.xaml`)
- Full design and roadmap: `ARCHITECTURE.md`

## MainWindow
- 360x540 default, resizable, MinWidth/MinHeight
- WindowStyle=None, AllowsTransparency=True, custom TitleBar (36px, `HeaderBrush`, DragMove)
- TitleBar buttons: Settings, Pin (Topmost), Minimize to tray, Maximize/Restore. No close button: quit via tray menu, taskbar, or Alt+F4
- Body is `PaneLayoutView`: 1 or 2 `PaneView` (vertical or horizontal split with a `GridSplitter`)
- Each pane shows one widget, picked with a ComboBox at the bottom-left of the pane (visible on mouse hover)

## Pane scaling
- Default: the widget sits in a `Viewbox` (Uniform) at its design size (`DesignWidth` x `DesignHeight`) and scales with the pane
- Fill mode: the widget fills the pane at scale 1, no margin, transparent background. Enable it with either:
  - `ctl:PaneHints.FillPane="True"` on the root `UserControl` of the widget View, or
  - the widget ViewModel implements `IFillPaneWidget`
- A fill-mode View must not set a fixed `Width`/`Height` (use `MinWidth`/`MinHeight` only)

## Board layout (chế độ thứ hai, bên cạnh Pane)
- `AppSettings.LayoutMode`: `"pane"` (mặc định) hoặc `"board"`, chọn trong `SettingsWindow` (nhóm "Bố cục"), chỉ áp dụng sau khi bấm Lưu; `MainWindow` dựng `PaneLayoutView` hoặc `BoardLayoutView` bằng `ContentControl` + `DataTemplate` theo `MainViewModel.IsBoardMode` — chỉ tạo đúng view của chế độ đang chọn (không dùng `Visibility=Collapsed`), để widget của chế độ kia thật sự `Unloaded`/`OnHidden` và dừng hẳn.
- `Controls/MasonryPanel.cs`: `Panel` tự viết xếp các thẻ theo cột kiểu Pinterest (chọn cột đáy thấp nhất), `MinColumnWidth`/`Gap`, attached property `ColumnSpan`. `HitTestInsertIndex` tính vị trí chèn khi kéo thả.
- `Controls/WidgetCardView.xaml(.cs)`: khung một thẻ (tay nắm "⋮⋮", tiêu đề, nút ✕ nhỏ `CardCloseBtn`, nội dung widget qua `DataTemplate` của `WidgetTemplates.xaml`, vùng kéo đổi cỡ `ResizeStrip` đè lên 8px cuối cùng — **không đặt `Grid.Row` riêng cho nó**, nếu không sẽ tạo một dải trống cố định dưới mọi thẻ).
- `ViewModels/BoardViewModel.cs` + `BoardCardViewModel`: `ObservableCollection<BoardCardViewModel> Cards`; nạp lần lượt từng widget sau khi cửa sổ đã hiện (`LoadWidgetsAsync`, mỗi thẻ có `IsLoading`/`LoadingSpinner` trước khi widget thật được tạo); `MoveCard` dùng `Cards.Move` (không bao giờ Remove+Insert, nếu không WPF sẽ huỷ/tạo lại container và widget bên trong); `AddWidget`/`RemoveCard`; lưu bố cục (`WidgetKey`, `CardHeight`, `ColumnSpan`, thứ tự) dạng JSON trong `AppSettings` (`BoardLayout`), có debounce khi ghi.
- Kéo thả sắp xếp: trong lúc còn giữ chuột (`Dragging`), bố cục các thẻ khác **đứng yên**, chỉ một bản sao mờ theo chuột và một khung placeholder viền đứt (phần tử giả, không phải widget thật) hiện tại vị trí sẽ chèn. Chỉ khi thả chuột (`DragEnded`) mới gọi `MoveCard` đúng một lần. Thẻ thật đang bị kéo được ẩn bằng `Opacity=0` + `IsHitTestVisible=False`, **không bao giờ `Visibility=Collapsed`** vì tay nắm "⋮⋮" giữ `Mouse Capture` nằm bên trong chính nó — Collapsed sẽ gỡ nó khỏi cây trực quan và WPF tự huỷ Capture ngay lập tức.
- Đổi cỡ thẻ: kéo `ResizeStrip` ở cạnh dưới, chiều cao nhảy theo nấc 30px, ghi thẳng vào `BoardCardViewModel.CardHeight` (an toàn vì không đổi thứ tự `Cards`), lưu lại cùng cơ chế debounce trên.
- `WidgetCard` style (`Themes/PaneStyles.xaml`) có `Trigger Property="ctl:WidgetHost.IsInCard" Value="True"` để bỏ viền/bo góc/nền khi nằm trong Board — trigger này phải đặt cả `Margin="0"` **và** `Padding="0"`; thiếu `Padding` sẽ để lại khoảng trắng quanh nội dung dù `Margin` đã về 0 (lỗi đã gặp với các widget `BasedOn="{StaticResource WidgetCard}"` không tự ghi đè `Padding`, xem `WIDGET_GUIDE.md` mục 13).

## WindowStateService
- Saves Left/Top/Width/Height/Topmost to settings.json in AppData (normal bounds, via RestoreBounds)
- Restores on startup; bounds check falls back to primary screen center

## Theme & SettingsWindow
- `Models/ThemePreset.cs`: `ThemePreset(Id, Name, IsDark, BaseBg, Surface, Header, SolidBg, Accent, Text, Muted, Border)` and `ThemePresets.All` (8 presets: 5 Dark + 3 Light)
  - Dark: indigo (default), catppuccin, nord, matcha, amber. Light: paper, milk, latte
- `AppSettings` stores `ThemeId` (default `indigo`) and `BgOpacity` (20..100); `App.xaml.cs` reloads both at startup
- Độ trong suốt đang tạm tắt (opacity luôn 100%), UI thanh trượt ẩn.
- `Services/ThemeService.ApplyTheme(themeId, opacityPercent)` creates new `SolidColorBrush` objects (avoids frozen brushes) and sets them in `Application.Current.Resources`:
  - `BgBrush`, `SurfaceBrush`: alpha follows opacity
  - `HeaderBrush`, `SolidBgBrush`: always opaque
  - `AccentBrush`, `TextBrush`, `MutedBrush`, `BorderBrush`: from the preset
- `SettingsWindow` (`Views/SettingsWindow.xaml`, `ViewModels/SettingsViewModel.cs`):
  - Live preview when changing theme or the opacity slider; **Save** writes to DB; **Cancel** or closing without saving reverts
  - Same frame as MainWindow (borderless, transparent, 36px TitleBar, close button with `HeaderBtn` style)
  - 8 themes in a 2x4 grid with color dots; "Screen orientation" (portrait/landscape) and "Split window" share one row

## Widgets
Implemented:
1. **Clock** - kiểu số hoặc kiểu kim (`Controls/AnalogClockControl`), nút 🕒 ở góc trên phải hiện khi rê chuột, lưu `ClockSettings.UseAnalog`; FillPane
2. **KoiPond** - koi pond animation, "Vui vẻ" (mood) percentage, feed button; borders/text follow `DynamicResource`, pond background stays dark on every theme
3. **GmailInbox** - read-only Gmail inbox (details below)
4. **Weather** (`Widgets/Weather/`): Open-Meteo, chọn 1 trong 34 tỉnh/thành (`WeatherCities`), làm mới mỗi 15 phút khi đang hiện, có chờ 1 phút sau lỗi; FillPane; icon và nhiệt độ dùng `AccentBrush`
5. **SysMonitor** (`Widgets/SysMonitor/`): CPU gauge + mạng ↓/↑, ring RAM/Disk, sparkline 60s, top process theo RAM; FillPane; HighCpuMessage.

Planned: Todo, Pomodoro, Pet, Garden, Relax (see `ARCHITECTURE.md`, section 7 and 10).

## GmailInbox widget
- Google OAuth (Desktop app client), scope `gmail.readonly`
- `Resources/credentials.json` is the OAuth client file: copied to output via `CopyToOutputDirectory`, listed in `.gitignore`, never commit it
- Token stored as files in `%LocalAppData%\MiniDashboard\gmail-token`
- Auto sign-in with the saved token (`TrySilentSignInAsync`); the Sign in button shows only when auto sign-in fails; an expired or revoked token is deleted
- Mailbox/label picker: real labels from Gmail (`IGmailLabelSource`); if they cannot be read, default to INBOX and hide the row
- Unread mail: dot before the sender and bold text. Clicking a mail opens it in Gmail on the web
- Skip Spam and New-mail banner are settings that default to on (no UI)
- Polls every `PollIntervalSeconds` (min 15s), only while the widget is shown
- Google Cloud app in Testing mode: refresh token expires in about 7 days, so sign in again

## Conventions
- Colors/brushes come from `DynamicResource` keys: `BgBrush`, `SurfaceBrush`, `HeaderBrush`, `SolidBgBrush`, `AccentBrush`, `TextBrush`, `MutedBrush`, `BorderBrush`; no hard-coded colors
- C# 14, `Nullable` on, file-scoped namespaces, namespace = `MiniDashboard.<Folder>`
- No business logic in code-behind
- Quy tắc tạo widget và danh sách style/control dùng chung: xem `WIDGET_GUIDE.md`

## NuGet
See `MiniDashboard.csproj` for exact versions. Main packages:
- CommunityToolkit.Mvvm
- Hardcodet.NotifyIcon.Wpf
- Microsoft.EntityFrameworkCore.Sqlite
- Google.Apis.Gmail.v1
