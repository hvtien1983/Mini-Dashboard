# Giai đoạn 0b — Chỉnh TitleBar (Bước 0009-1 đến 0009-5)

Làm SAU bước 0009 và TRƯỚC bước 0010 (`KILO_PHASE1.md`).

Kết quả cuối giai đoạn:

- TitleBar có 4 nút theo thứ tự: **⚙ Cài đặt · 📌 Ghim · — Thu nhỏ · ☐ Phóng to/Khôi phục**. Không còn nút ✕; thoát bằng tray (**Thoát**), chuột phải icon trên taskbar, hoặc Alt+F4.
- Nút ⚙ mở một cửa sổ Cài đặt rỗng (tạm thời).
- Phóng to nằm trong vùng làm việc (không che taskbar). Khi đang phóng to, TitleBar tự ẩn và chỉ hiện khi rê chuột lên mép trên.

Cách dùng giống các giai đoạn trước: mỗi bước một task mới trong Kilo, dán nguyên khối, chờ dòng "đã xong", rồi commit.

---

## Bước 0009-1 — Đổi nút TitleBar

````
Bước 0009-1 — Đổi nút TitleBar: thêm ⚙, bỏ ✕, thêm Phóng to/Khôi phục

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Views/MainWindow.xaml, Views/MainWindow.xaml.cs

Việc cần làm:
1. Trong Views/MainWindow.xaml, tìm <StackPanel Orientation="Horizontal" HorizontalAlignment="Right" ...> nằm trong Border x:Name="Header". THAY TOÀN BỘ các Button bên trong bằng đúng 4 nút sau (giữ nguyên thẻ StackPanel và thuộc tính của nó). Thứ tự từ trái sang phải: Cài đặt, Ghim, Thu nhỏ, Phóng to. KHÔNG còn nút ✕:

```xml
            <Button Content="⚙" ToolTip="Cài đặt" Click="Settings_Click" Style="{DynamicResource HeaderBtn}"/>
            <Button Content="📌" ToolTip="Ghim trên cùng" Click="Pin_Click" Style="{DynamicResource HeaderBtn}"/>
            <Button Content="—" ToolTip="Thu xuống khay hệ thống" Click="Minimize_Click" Style="{DynamicResource HeaderBtn}"/>
            <Button x:Name="MaximizeButton" Content="☐" ToolTip="Phóng to" Click="Maximize_Click" Style="{DynamicResource HeaderBtn}"/>
```

2. Trong Views/MainWindow.xaml.cs:
   - XÓA method Close_Click.
   - THÊM 2 method:

```csharp
    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        // Mở cửa sổ Cài đặt: làm ở bước 0009-2
    }

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
```

   - Giữ nguyên Pin_Click, Minimize_Click (vẫn gọi Hide()), Header_MouseLeftButtonDown, SaveState, OnClosing và mọi thứ khác.

Xong thì trả lời đúng một dòng: "Bước 0009-1 đã xong giờ đợi prompt bước 0009-2".
````

## Bước 0009-2 — Cửa sổ Cài đặt rỗng

````
Bước 0009-2 — Cửa sổ Cài đặt rỗng và nối nút ⚙

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Views/SettingsWindow.xaml, Views/SettingsWindow.xaml.cs (tạo mới), Views/MainWindow.xaml.cs

Việc cần làm:
1. Tạo Views/SettingsWindow.xaml:

```xml
<Window x:Class="MiniDashboard.Views.SettingsWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Cài đặt" Width="420" Height="520"
        WindowStartupLocation="CenterOwner" ShowInTaskbar="False"
        Background="{DynamicResource BgBrush}">
  <Grid Margin="16">
    <TextBlock Text="Cài đặt - sẽ bổ sung sau" FontSize="16"
               Foreground="{DynamicResource TextBrush}"/>
  </Grid>
</Window>
```

2. Tạo Views/SettingsWindow.xaml.cs:

```csharp
using System.Windows;

namespace MiniDashboard.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow() { InitializeComponent(); }
}
```

3. Trong Views/MainWindow.xaml.cs: thay thân method Settings_Click (đang chỉ có comment) bằng:

```csharp
        var win = new SettingsWindow { Owner = this };
        win.ShowDialog();
```

Xong thì trả lời đúng một dòng: "Bước 0009-2 đã xong giờ đợi prompt bước 0009-3".
````

## Bước 0009-3 — Phóng to không che taskbar

````
Bước 0009-3 — Hook để phóng to nằm trong vùng làm việc

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Helpers/MaximizeHook.cs (tạo mới), Views/MainWindow.xaml.cs

Bối cảnh: cửa sổ WindowStyle=None khi Maximize sẽ phủ cả taskbar. Cách sửa chuẩn: bắt WM_GETMINMAXINFO và đặt vị trí/kích thước phóng to bằng vùng làm việc (work area) của màn hình hiện tại.

Việc cần làm:
1. Tạo Helpers/MaximizeHook.cs:

```csharp
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MiniDashboard.Helpers;

public static class MaximizeHook
{
    private const int WM_GETMINMAXINFO = 0x0024;
    private const int MONITOR_DEFAULTTONEAREST = 2;

    public static void Attach(Window window)
    {
        window.SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
        };
    }

    private static IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_GETMINMAXINFO)
            ApplyWorkArea(hwnd, lParam);

        // KHÔNG đặt handled = true, để WPF vẫn áp MinWidth/MinHeight.
        return IntPtr.Zero;
    }

    private static void ApplyWorkArea(IntPtr hwnd, IntPtr lParam)
    {
        IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        if (monitor == IntPtr.Zero) return;

        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(monitor, ref info)) return;

        var mmi = Marshal.PtrToStructure<MINMAXINFO>(lParam);
        mmi.ptMaxPosition.x = info.rcWork.left - info.rcMonitor.left;
        mmi.ptMaxPosition.y = info.rcWork.top - info.rcMonitor.top;
        mmi.ptMaxSize.x = info.rcWork.right - info.rcWork.left;
        mmi.ptMaxSize.y = info.rcWork.bottom - info.rcWork.top;
        Marshal.StructureToPtr(mmi, lParam, true);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int x; public int y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int left; public int top; public int right; public int bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINT ptReserved;
        public POINT ptMaxSize;
        public POINT ptMaxPosition;
        public POINT ptMinTrackSize;
        public POINT ptMaxTrackSize;
    }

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

2. Trong Views/MainWindow.xaml.cs: trong constructor, ngay sau dòng `InitializeComponent();` thêm `MaximizeHook.Attach(this);` và thêm `using MiniDashboard.Helpers;` ở đầu file. Giữ nguyên mọi dòng khác.

Xong thì trả lời đúng một dòng: "Bước 0009-3 đã xong giờ đợi prompt bước 0009-4".
````

## Bước 0009-4 — Giao diện theo trạng thái cửa sổ

````
Bước 0009-4 — Giao diện theo WindowState: nút, bo góc, double-click, lưu vị trí

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Views/MainWindow.xaml, Views/MainWindow.xaml.cs

Việc cần làm:
1. Views/MainWindow.xaml: thêm x:Name="RootBorder" cho Border NGOÀI CÙNG (Border nằm ngay dưới thẻ <Window>, có Background="{DynamicResource BgBrush}" và CornerRadius="12"). Không đổi thuộc tính khác.

2. Views/MainWindow.xaml.cs:
   a. Trong constructor, sau dòng `MaximizeHook.Attach(this);` thêm: `StateChanged += (_, _) => ApplyWindowStateVisuals();`
   b. Thêm method:

```csharp
    private void ApplyWindowStateVisuals()
    {
        bool max = WindowState == WindowState.Maximized;

        RootBorder.CornerRadius = max ? new CornerRadius(0) : new CornerRadius(12);
        RootBorder.BorderThickness = max ? new Thickness(0) : new Thickness(1);
        Header.CornerRadius = max ? new CornerRadius(0) : new CornerRadius(12, 12, 0, 0);

        MaximizeButton.Content = max ? "❐" : "☐";
        MaximizeButton.ToolTip = max ? "Khôi phục" : "Phóng to";
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
```

   c. Sửa Maximize_Click thành: `ToggleMaximize();`
   d. THAY method Header_MouseLeftButtonDown bằng (double-click bật/tắt phóng to; đang phóng to thì không kéo):

```csharp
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
```

   e. THAY method SaveState bằng (khi đang phóng to/thu nhỏ thì lưu cỡ thường qua RestoreBounds):

```csharp
    private void SaveState()
    {
        var b = WindowState == WindowState.Normal
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;
        _windowState.Save(new WindowStateService.State(b.Left, b.Top, b.Width, b.Height, Topmost));
    }
```

Xong thì trả lời đúng một dòng: "Bước 0009-4 đã xong giờ đợi prompt bước 0009-5".
````

## Bước 0009-5 — TitleBar tự ẩn khi phóng to

````
Bước 0009-5 — TitleBar tự ẩn khi phóng to, hiện khi rê chuột lên mép trên

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Views/MainWindow.xaml, Views/MainWindow.xaml.cs

Ý tưởng: TitleBar (Border x:Name="Header") trở thành lớp phủ cố định cao 36px ở mép trên. Khi bình thường, hàng 0 của Grid cao 36 nên lớp phủ nằm đúng chỗ. Khi phóng to, hàng 0 cao 0, TitleBar bị ẩn, và một dải "vùng nóng" mỏng ở mép trên làm TitleBar hiện ra khi chuột chạm vào.

Việc cần làm:
1. Views/MainWindow.xaml:
   a. Trong Grid.RowDefinitions, đổi hàng đầu tiên thành `<RowDefinition x:Name="HeaderRow" Height="36"/>` (giữ nguyên hàng còn lại).
   b. Trên Border x:Name="Header": THÊM các thuộc tính `Grid.RowSpan="2" VerticalAlignment="Top" Height="36" Panel.ZIndex="10" MouseEnter="Header_MouseEnter" MouseLeave="Header_MouseLeave"`. Giữ nguyên các thuộc tính hiện có (Background, CornerRadius, MouseLeftButtonDown).
   c. Thêm Border sau đây NGAY SAU thẻ đóng của Border x:Name="Header" (cùng cấp, trong Grid):

```xml
      <Border x:Name="HotZone" Grid.RowSpan="2" VerticalAlignment="Top" Height="4"
              Background="Transparent" Panel.ZIndex="11" Visibility="Collapsed"
              MouseEnter="HotZone_MouseEnter"/>
```

2. Views/MainWindow.xaml.cs:
   a. Thêm `using System.Windows.Threading;` ở đầu file nếu chưa có.
   b. Thêm field vào class:
      `private readonly DispatcherTimer _hideTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };`
   c. Trong constructor, sau dòng đăng ký StateChanged, thêm:

```csharp
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            if (WindowState == WindowState.Maximized && !Header.IsMouseOver)
                HideHeader();
        };
```

   d. Thêm các method:

```csharp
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
        _hideTimer.Start();   // dự phòng: Tick sẽ kiểm tra chuột còn trên Header không
    }

    private void Header_MouseEnter(object sender, MouseEventArgs e) => _hideTimer.Stop();

    private void Header_MouseLeave(object sender, MouseEventArgs e)
    {
        if (WindowState == WindowState.Maximized) _hideTimer.Start();
    }
```

   e. THAY TOÀN BỘ method ApplyWindowStateVisuals (từ bước 0009-4) bằng:

```csharp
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
```

3. Chạy `dotnet build` (0 error), rồi báo ngắn gọn (không quá 8 dòng): danh sách các file đã đổi/thêm trong giai đoạn này (Views/MainWindow.xaml, Views/MainWindow.xaml.cs, Views/SettingsWindow.xaml(.cs), Helpers/MaximizeHook.cs) và xác nhận không còn tham chiếu `Close_Click` trong Views/.

Xong thì trả lời thêm đúng một dòng: "Bước 0009-5 đã xong giờ đợi prompt bước 0010".
````

---

## Kiểm tra bằng tay sau Bước 0009-5 (bạn tự chạy)

Trước khi chạy, thoát hẳn bản app đang mở (chuột phải tray → **Thoát**) để `dotnet build` không bị khóa file.

1. TitleBar có đúng 4 nút **⚙ 📌 — ☐**, không còn ✕. (PASS)
2. Bấm ⚙: hiện cửa sổ "Cài đặt" rỗng (modal); đóng nó bằng nút ✕ của chính cửa sổ đó. (PASS)
3. Bấm ☐: cửa sổ phóng to **vừa vùng làm việc, KHÔNG che taskbar**; hết bo góc; TitleBar biến mất. (PASS)
4. Rê chuột lên sát mép trên màn hình: TitleBar hiện; rời chuột khoảng nửa giây thì ẩn lại. (PASS)
5. Khi TitleBar đang hiện, bấm ❐ (hoặc double-click vào TitleBar): cửa sổ trở về cỡ và vị trí cũ, TitleBar cố định trở lại, bo góc trở lại. (PASS)
6. Phóng to rồi thoát qua tray (**Thoát**) và mở lại: app lên ở cỡ thường, đúng vị trí cũ (không bị kẹt kích thước toàn màn hình). (PASS)
7. Thoát bằng chuột phải icon app trên taskbar → **Đóng cửa sổ** (khi cửa sổ đang hiện), và bằng Alt+F4: app đều thoát. (PASS)
8. Kéo cửa sổ sang màn hình phụ rồi phóng to: nằm trọn màn hình phụ. (PASS)

Nếu taskbar vẫn bị che hoặc cửa sổ lệch vài pixel, báo mình kèm ảnh chụp: có phương án dự phòng (đặt `handled = true` trong hook và tự áp MinWidth/MinHeight).

Nếu đạt: `git add -A` rồi `git commit -m "Phase 0b: TitleBar moi, maximize, auto-hide"`, sau đó sang `KILO_PHASE1.md` (Bước 0010).
