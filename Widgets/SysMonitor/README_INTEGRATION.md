# SysMonitor — Hướng dẫn tích hợp

## File đã tạo

```
Controls/
  GaugeControl.cs          # Đồng hồ tốc độ (CPU)
  RingProgressControl.cs   # Vòng tròn (RAM / Disk)
  SparklineControl.cs      # Đường sparkline 60s

Widgets/SysMonitor/
  SysMonitorDefinition.cs
  SysMonitorViewModel.cs
  SysMonitorView.xaml(+.cs)
  SysMonitorSettings.cs
  SysMonitorModels.cs
```

## 1. Đăng ký Definition

Trong `Services/WidgetRegistry.cs` (hoặc nơi đăng ký các definition):

```csharp
registry.Register(new SysMonitorDefinition());
```

## 2. DataTemplate

Trong `Resources/WidgetTemplates.xaml` thêm:

```xml
<DataTemplate DataType="{x:Type sysmon:SysMonitorViewModel}">
  <sysmon:SysMonitorView/>
</DataTemplate>
```

(và khai báo `xmlns:sysmon="clr-namespace:MiniDashboard.Widgets.SysMonitor"`)

## 3. HighCpuMessage

Nếu chưa có trong `Core/Messages/`:

```csharp
namespace MiniDashboard.Core.Messages;

public sealed record HighCpuMessage(double Percent);
```

## 4. Giao diện & hành vi

| Thành phần | Kiểu | Mô tả |
|---|---|---|
| **CPU** | `GaugeControl` (speedometer) | 0–100%, kim + cung AccentBrush |
| **Mạng** | Panel tốc độ ↓/↑ | KB/s hoặc MB/s, cập nhật mỗi giây |
| **Sparkline** | 60 mẫu | CPU và tổng mạng |
| **RAM / Ổ đĩa** | `RingProgressControl` | % + dung lượng dùng/tổng |
| **Tiến trình** | Top theo RAM | 3 tiến trình (cấu hình được) |

- FillPane: `ctl:PaneHints.FillPane="True"` + `IFillPaneWidget`
- Chỉ lấy mẫu khi `OnShown` / `OnTick` (dừng khi ẩn)
- Màu 100% `DynamicResource`
- Style: `WidgetCard`, `WidgetSectionTitle`, `WidgetCaption`
- Gửi `HighCpuMessage` khi CPU ≥ ngưỡng (mặc định 80%)

## 5. Lưu ý kỹ thuật

- CPU dùng `Processor Information / % Processor Utility / _Total` (fallback `Processor / % Processor Time`).
- RAM: P/Invoke `GlobalMemoryStatusEx`.
- Mạng: hiệu số `GetIPv4Statistics()` trên các interface Up (bỏ Loopback/Tunnel).
- Ổ đĩa: ổ hệ thống (`Environment.SystemDirectory`).
- Top process hiện theo **RAM** (WorkingSet) vì % CPU theo từng process tốn kém hơn và cần sampling phức tạp hơn; có thể nâng cấp sau.
- Constructor ViewModel **không** gọi mạng / SaveSettings / timer.
