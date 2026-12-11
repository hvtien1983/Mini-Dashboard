# Giai đoạn 0 — Dọn repo, tray, lưu vị trí cửa sổ (Bước 0001–0009)

Kết quả cuối giai đoạn: cửa sổ nhớ vị trí, có tray icon, thu nhỏ rồi mở lại được, nút header có giao diện đúng, cửa sổ được tạo bằng code (chuẩn bị cho DI ở giai đoạn 1).

## Chuẩn bị (bạn tự làm, một lần)

1. Tạo nhánh: `git switch -c feature/widget-framework`
2. Đặt `ARCHITECTURE.md` ở gốc repo.
3. Đặt `kilo-rules.md` thành `.kilocode/rules/mini-dashboard.md`. Nếu bản Kilo của bạn dùng `kilo.jsonc`, thêm đường dẫn file này vào mảng `instructions`. Nếu rules không được nạp thì vẫn chạy được, vì mỗi bước đã mang sẵn một dòng "Luật" ngắn.
4. Cài công cụ EF (cần cho giai đoạn 1): `dotnet tool install --global dotnet-ef --version 8.0.11`
5. Mở Kilo Code, chọn mode **Code**.

## Cách dùng

1. Mỗi bước: mở **task/chat mới** trong Kilo (để không dồn ngữ cảnh), rồi dán nguyên khối prompt của bước đó.
2. Chờ Kilo trả đúng dòng `Bước xxxx đã xong giờ đợi prompt bước yyyy`. Chưa thấy dòng này thì **không** sang bước sau.
3. Commit làm điểm phục hồi: `git add -A` rồi `git commit -m "Bước xxxx"`.
4. Bước nào hỏng: `git restore .` và `git clean -fd` đưa về commit gần nhất, rồi dán lại bước đó.

---

## Bước 0001 — Kiểm tra build gốc

````
Bước 0001 — Kiểm tra build gốc

Luật: chỉ làm bước này · KHÔNG sửa bất kỳ file nào · không git · không `dotnet run`.

Việc cần làm:
1. Chạy `dotnet build` ở thư mục chứa MiniDashboard.csproj.
2. Báo: số error, số warning, và liệt kê tối đa 10 dòng error/warning (nếu có).

Xong thì trả lời đúng một dòng: "Bước 0001 đã xong giờ đợi prompt bước 0002".
````

## Bước 0002 — Xóa MainWindow thừa ở thư mục gốc

````
Bước 0002 — Xóa MainWindow thừa ở thư mục gốc

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

Bối cảnh: repo có 2 cửa sổ chính. Cái đang dùng là Views/MainWindow.xaml (App.xaml trỏ tới nó). Cái ở thư mục gốc là file mẫu rỗng, không dùng.

Việc cần làm:
1. XÓA 2 file ở THƯ MỤC GỐC (cùng cấp MiniDashboard.csproj): MainWindow.xaml và MainWindow.xaml.cs.
2. TUYỆT ĐỐI KHÔNG xóa/sửa Views/MainWindow.xaml và Views/MainWindow.xaml.cs.
3. Liệt kê các file tên MainWindow* còn lại trong repo (bỏ qua bin/obj): phải còn đúng 2 file, đều nằm trong Views/.
4. Chạy `dotnet build`, phải 0 error.

Xong thì trả lời đúng một dòng: "Bước 0002 đã xong giờ đợi prompt bước 0003".
````

## Bước 0003 — Style nút header (HeaderBtn)

````
Bước 0003 — Thêm style HeaderBtn

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Themes/DarkTheme.xaml

Bối cảnh: Views/MainWindow.xaml dùng {DynamicResource HeaderBtn} cho 3 nút header nhưng style này chưa được định nghĩa.

Việc cần làm: thêm đoạn sau vào Themes/DarkTheme.xaml, ngay TRƯỚC thẻ đóng </ResourceDictionary>. Giữ nguyên các brush đang có.

```xml
  <Style x:Key="HeaderBtn" TargetType="Button">
    <Setter Property="Width" Value="28"/>
    <Setter Property="Height" Value="24"/>
    <Setter Property="Margin" Value="2,0"/>
    <Setter Property="FontSize" Value="12"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Foreground" Value="{DynamicResource TextBrush}"/>
    <Setter Property="Background" Value="Transparent"/>
    <Setter Property="BorderThickness" Value="0"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="Button">
          <Border x:Name="Bd" Background="{TemplateBinding Background}" CornerRadius="6">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter TargetName="Bd" Property="Background" Value="{DynamicResource BorderBrush}"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
```

Xong thì trả lời đúng một dòng: "Bước 0003 đã xong giờ đợi prompt bước 0004".
````

## Bước 0004 — Khôi phục vị trí cửa sổ khi khởi động

````
Bước 0004 — Khôi phục vị trí cửa sổ khi khởi động

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Views/MainWindow.xaml.cs

Bối cảnh: Services/WindowStateService.cs đã có (Load/Save, record State(Left, Top, Width, Height, Topmost)) nhưng chưa được dùng.

Việc cần làm: THAY TOÀN BỘ nội dung Views/MainWindow.xaml.cs bằng:

```csharp
using System.Windows;
using System.Windows.Input;
using MiniDashboard.Services;

namespace MiniDashboard.Views;

public partial class MainWindow : Window
{
    private readonly WindowStateService _windowState = new();

    public MainWindow()
    {
        InitializeComponent();
        RestoreState();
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

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left) DragMove();
    }

    private void Pin_Click(object sender, RoutedEventArgs e) { Topmost = !Topmost; }

    private void Minimize_Click(object sender, RoutedEventArgs e) { Hide(); }

    private void Close_Click(object sender, RoutedEventArgs e) { Application.Current.Shutdown(); }
}
```

Không sửa Views/MainWindow.xaml.

Xong thì trả lời đúng một dòng: "Bước 0004 đã xong giờ đợi prompt bước 0005".
````

## Bước 0005 — Lưu vị trí khi đóng và khi bấm Pin

````
Bước 0005 — Lưu vị trí khi đóng và khi bấm Pin

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Views/MainWindow.xaml.cs

Việc cần làm (sửa file đã có từ bước 0004, giữ nguyên phần còn lại):
1. Thêm 2 thành viên vào class MainWindow:

```csharp
    private void SaveState()
    {
        if (WindowState != WindowState.Normal) return;
        _windowState.Save(new WindowStateService.State(Left, Top, Width, Height, Topmost));
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        SaveState();
        base.OnClosing(e);
    }
```

2. Sửa Pin_Click thành: `Topmost = !Topmost; SaveState();`
3. Sửa Close_Click thành: `Close();` (thay cho Application.Current.Shutdown(); ứng dụng vẫn tự thoát khi cửa sổ chính đóng).

Xong thì trả lời đúng một dòng: "Bước 0005 đã xong giờ đợi prompt bước 0006".
````

## Bước 0006 — Tạo icon cho tray bằng code

````
Bước 0006 — Tạo icon cho tray bằng code

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Helpers/IconFactory.cs (tạo mới; tạo thư mục Helpers nếu chưa có)

Bối cảnh: dự án chưa có file .ico. Ta vẽ icon bằng System.Drawing (package System.Drawing.Common đã có sẵn trong csproj).

Việc cần làm: tạo Helpers/IconFactory.cs với nội dung:

```csharp
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace MiniDashboard.Helpers;

public static class IconFactory
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon CreateTrayIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var brush = new SolidBrush(Color.FromArgb(0x7C, 0x5C, 0xFC));
            g.FillEllipse(brush, 1, 1, 30, 30);
            using var font = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel);
            using var fmt = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString("M", font, Brushes.White, new RectangleF(0, 0, 32, 32), fmt);
        }

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(hIcon);
            return (Icon)tmp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }
}
```

Xong thì trả lời đúng một dòng: "Bước 0006 đã xong giờ đợi prompt bước 0007".
````

## Bước 0007 — TrayService

````
Bước 0007 — TrayService

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: Services/TrayService.cs (tạo mới)

Bối cảnh: package Hardcodet.NotifyIcon.Wpf 2.0.1 đã có trong csproj (namespace Hardcodet.Wpf.TaskbarNotification). Helpers/IconFactory.CreateTrayIcon() đã có từ bước 0006.

Việc cần làm: tạo Services/TrayService.cs với nội dung:

```csharp
using System.Windows;
using System.Windows.Controls;
using Hardcodet.Wpf.TaskbarNotification;
using MiniDashboard.Helpers;

namespace MiniDashboard.Services;

public sealed class TrayService : IDisposable
{
    private readonly Window _window;
    private TaskbarIcon? _icon;

    public TrayService(Window window) => _window = window;

    public void Initialize()
    {
        var menu = new ContextMenu();

        var toggle = new MenuItem { Header = "Hiện / Ẩn" };
        toggle.Click += (_, _) => Toggle();

        var exit = new MenuItem { Header = "Thoát" };
        exit.Click += (_, _) => _window.Close();

        menu.Items.Add(toggle);
        menu.Items.Add(new Separator());
        menu.Items.Add(exit);

        _icon = new TaskbarIcon
        {
            Icon = IconFactory.CreateTrayIcon(),
            ToolTipText = "Mini Dashboard",
            ContextMenu = menu
        };
        _icon.TrayMouseDoubleClick += (_, _) => ShowWindow();
    }

    public void ShowWindow()
    {
        _window.Show();
        if (_window.WindowState == WindowState.Minimized)
            _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void Toggle()
    {
        if (_window.IsVisible) _window.Hide();
        else ShowWindow();
    }

    public void Dispose()
    {
        _icon?.Dispose();
        _icon = null;
    }
}
```

Chưa nối vào App ở bước này.

Xong thì trả lời đúng một dòng: "Bước 0007 đã xong giờ đợi prompt bước 0008".
````

## Bước 0008 — Tạo cửa sổ bằng code và nối tray

````
Bước 0008 — Tạo cửa sổ bằng code và nối tray

Luật: chỉ làm bước này · chỉ đụng file nêu dưới đây · không git · không `dotnet run` · cuối bước chạy `dotnet build` phải 0 error (lỗi: tự sửa tối đa 2 lần rồi báo nguyên văn lỗi và DỪNG).

File được phép đụng: App.xaml, App.xaml.cs

Việc cần làm:
1. Trong App.xaml: XÓA thuộc tính StartupUri="Views/MainWindow.xaml" khỏi thẻ <Application>. Giữ nguyên phần Resources/MergedDictionaries.
2. THAY TOÀN BỘ App.xaml.cs bằng:

```csharp
using System.Windows;
using MiniDashboard.Services;

namespace MiniDashboard;

public partial class App : Application
{
    private TrayService? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var window = new Views.MainWindow();
        MainWindow = window;
        window.Show();

        _tray = new TrayService(window);
        _tray.Initialize();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        base.OnExit(e);
    }
}
```

Lưu ý: dùng `Views.MainWindow` (không dùng tên trần `MainWindow`, vì trong class App nó là thuộc tính Application.MainWindow).

Xong thì trả lời đúng một dòng: "Bước 0008 đã xong giờ đợi prompt bước 0009".
````

## Bước 0009 — Báo cáo trạng thái cuối giai đoạn 0

````
Bước 0009 — Báo cáo trạng thái cuối giai đoạn 0

Luật: chỉ làm bước này · KHÔNG sửa bất kỳ file nào · không git commit/push · không `dotnet run`.

Việc cần làm:
1. Chạy `dotnet build`, báo số error/warning.
2. Chạy `git status --short` (chỉ đọc) và liệt kê các file đã đổi/thêm/xóa.
3. Liệt kê cây file (bỏ bin/obj) của các thư mục: Views, Services, Helpers, Themes, ViewModels.
4. Xác nhận bằng cách đọc file: (a) App.xaml không còn StartupUri; (b) Themes/DarkTheme.xaml có style HeaderBtn; (c) Views/MainWindow.xaml.cs có SaveState và OnClosing.

Xong thì trả lời báo cáo ngắn (không quá 15 dòng) rồi thêm đúng một dòng: "Bước 0009 đã xong giờ đợi prompt bước 0010".
````

---

## Kiểm tra bằng tay sau Bước 0009 (bạn tự chạy)

Chạy bằng F5 trong VS Code (hoặc `dotnet run` trong terminal của bạn):

1. Cửa sổ hiện ra; khay hệ thống có icon tròn tím chữ "M". (PASS)
2. Bấm **—**: cửa sổ ẩn, icon vẫn còn. Nhấp đúp icon thì cửa sổ hiện lại. (PASS)
3. Chuột phải icon: có **Hiện / Ẩn** và **Thoát**; **Thoát** đóng app. (PASS)
4. Ba nút 📌 — ✕ có hiệu ứng khi rê chuột. (PASS)
5. Kéo cửa sổ sang màn hình phụ, bấm 📌, bấm ✕. Mở lại: cửa sổ nằm đúng chỗ cũ và còn ghim. File `%AppData%\MiniDashboard\settings.json` đã được tạo. (PASS)
6. Thử cố ý sửa `Left` trong `settings.json` thành `99999` rồi mở app: cửa sổ phải hiện giữa màn hình chính. (PASS)

Nếu đạt cả 6 mục: `git add -A` rồi `git commit -m "Phase 0: don repo, tray, luu vi tri"`, và qua `KILO_PHASE1.md`.
