using System.IO;
using MiniDashboard.Core;
using MiniDashboard.Core.Settings;
using MiniDashboard.Helpers;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.ClipboardHistory;

public sealed class ClipboardDefinition : IWidgetDefinition
{
    public string Key => "clipboard";
    public string DisplayName => "Clipboard";
    public string Icon => "📋";
    public WidgetSize DefaultSize => WidgetSize.Tall;
    public bool AllowMultiple => false;
    public double DesignWidth => 320;
    public double DesignHeight => 420;
    public double MinDesktopWidth => 220;
    public double MinDesktopHeight => 200;

    public const string MaxItems = "maxitems";
    public const string SaveImages = "saveimages";
    public const string KeepHistory = "keephistory";
    public const string Paused = "paused";

    public IReadOnlyList<WidgetInput> Inputs { get; } =
    [
        WidgetInput.Number(MaxItems, "Số mục giữ lại", 20, 5, 100, 5),
        WidgetInput.YesNo(SaveImages, "Lưu cả ảnh", true),
        WidgetInput.YesNo(KeepHistory, "Nhớ lịch sử khi mở lại app", true),
        WidgetInput.YesNo(Paused, "Tạm dừng").AsHidden()
    ];

    private ClipboardStore? _store;
    private ClipboardViewModel? _active;
    public WidgetViewModelBase Create(IServiceProvider services, WidgetInstance instance)
    {
        if (_active is { IsDisposed: false }) throw new InvalidOperationException("Đã có thẻ Clipboard.");
        // Dùng chung hàng đợi ghi khi gỡ rồi thêm lại thẻ ngay.
        _store ??= new ClipboardStore(Path.Combine(AppPaths.DataDir, "clipboard"));
        var vm = new ClipboardViewModel(instance, new ClipboardMonitor(), _store);
        _active = vm;
        vm.Disposed += () => { if (_active == vm) _active = null; };
        try { vm.Start(); }
        catch { vm.Dispose(); throw; }
        return vm;
    }
}
