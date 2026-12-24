using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Core.Settings;
using MiniDashboard.Models;

namespace MiniDashboard.Core;

public abstract class WidgetViewModelBase : ObservableObject, IDisposable
{
    protected WidgetViewModelBase(WidgetInstance instance)
    {
        Instance = instance;
        Settings = new WidgetSettings(instance.Inputs, instance.SettingsJson);
        Settings.Changed += HandleSettingChanged;
    }

    public WidgetInstance Instance { get; }

    /// <summary>Lấy/sửa giá trị các input đã đăng ký trong Definition. Sửa là tự lưu.</summary>
    public WidgetSettings Settings { get; }

    /// <summary>Có input để hiện trong cửa sổ cài đặt hay không.</summary>
    public bool HasSettings => Settings.HasVisibleInputs;

    /// <summary>Host (BoardViewModel) lắng nghe để lưu SettingsJson của từng thẻ.</summary>
    public event Action<WidgetViewModelBase>? SettingsChanged;

    /// <summary>Widget bị gỡ: cửa sổ cài đặt đang mở phải đóng theo.</summary>
    public event Action? Disposed;

    public bool IsDisposed { get; private set; }

    public virtual void OnShown() { }                 // tab/cửa sổ hiện: bật animation
    public virtual void OnHidden() { }                // tab/cửa sổ ẩn: dừng hẳn
    public virtual void OnTick(DateTime nowUtc) { }   // mỗi 1 giây từ TickService

    public void Dispose()
    {
        if (IsDisposed) return;
        IsDisposed = true;
        OnDispose();
        Disposed?.Invoke();
    }

    protected virtual void OnDispose() { }

    /// <summary>Một input vừa đổi, từ cửa sổ cài đặt hoặc từ chính widget: cập nhật hiển thị ở đây.</summary>
    protected virtual void OnSettingChanged(string name) { }

    private void HandleSettingChanged(string name)
    {
        if (IsDisposed) return;
        Instance.SettingsJson = Settings.ToJson();
        SettingsChanged?.Invoke(this);
        OnSettingChanged(name);
    }

    // Cách lưu cũ. Không dùng chung với Settings trong một widget: SaveSettings ghi đè toàn bộ SettingsJson.
    [Obsolete("Đăng ký Inputs trong Definition rồi dùng Settings.")]
    protected T GetSettings<T>() where T : new()
    {
        try { return JsonSerializer.Deserialize<T>(Instance.SettingsJson) ?? new T(); }
        catch { return new T(); }
    }

    [Obsolete("Đăng ký Inputs trong Definition rồi dùng Settings.")]
    protected void SaveSettings<T>(T value)
    {
        Instance.SettingsJson = JsonSerializer.Serialize(value);
        SettingsChanged?.Invoke(this);
    }
}