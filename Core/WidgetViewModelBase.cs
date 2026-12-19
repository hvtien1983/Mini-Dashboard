using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Models;

namespace MiniDashboard.Core;

public abstract class WidgetViewModelBase : ObservableObject, IDisposable
{
    protected WidgetViewModelBase(WidgetInstance instance) => Instance = instance;

    public WidgetInstance Instance { get; }

    /// <summary>Host (BoardViewModel) lắng nghe để lưu SettingsJson của từng thẻ.</summary>
    public event Action<WidgetViewModelBase>? SettingsChanged;

    public bool IsDisposed { get; private set; }

    public virtual void OnShown() { }                 // tab/cửa sổ hiện: bật animation
    public virtual void OnHidden() { }                // tab/cửa sổ ẩn: dừng hẳn
    public virtual void OnTick(DateTime nowUtc) { }   // mỗi 1 giây từ TickService

    public void Dispose()
    {
        if (IsDisposed) return;
        IsDisposed = true;
        OnDispose();
    }

    protected virtual void OnDispose() { }

    protected T GetSettings<T>() where T : new()
    {
        try { return JsonSerializer.Deserialize<T>(Instance.SettingsJson) ?? new T(); }
        catch { return new T(); }
    }

    protected void SaveSettings<T>(T value)
    {
        Instance.SettingsJson = JsonSerializer.Serialize(value);
        SettingsChanged?.Invoke(this);
    }
}