using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Core;
using MiniDashboard.Models;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public partial class PaneViewModel : ObservableObject
{
    private readonly LayoutViewModel _owner;
    private readonly WidgetRegistry _registry;
    private readonly IAppSettingsStore _store;
    private bool _suspend;

    public PaneViewModel(LayoutViewModel owner, WidgetRegistry registry, IAppSettingsStore store)
    {
        _owner = owner;
        _registry = registry;
        _store = store;
        Choices = registry.All.Select(d => new WidgetChoice(d.Key, d.DisplayName, d.Icon)).ToList();
    }

    public IReadOnlyList<WidgetChoice> Choices { get; }

    public string? CurrentKey { get; private set; }

    public bool IsActive { get; private set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWidget))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private WidgetViewModelBase? _widget;

    [ObservableProperty]
    private WidgetChoice? _selectedChoice;

    [ObservableProperty]
    private double _designWidth = 300;

    [ObservableProperty]
    private double _designHeight = 200;

    public bool HasWidget => Widget is not null;
    public bool IsEmpty => Widget is null;

    partial void OnSelectedChoiceChanged(WidgetChoice? value)
    {
        if (_suspend || value is null) return;
        _owner.UserPickedWidget(this, value.Key);
    }

    public void SetWidget(string? key)
    {
        Remember(key);
        Rebuild();
    }

    public void Remember(string? key)
    {
        CurrentKey = key;
        _suspend = true;
        SelectedChoice = key is null ? null : Choices.FirstOrDefault(c => c.Key == key);
        _suspend = false;
    }

    public void Activate(string? key)
    {
        IsActive = true;
        SetWidget(key);
    }

    public void Deactivate()
    {
        IsActive = false;
        Rebuild();
    }

    public void OnShown() { if (IsActive && Widget is { IsDisposed: false }) Widget.OnShown(); }

    public void OnHidden() { if (IsActive && Widget is { IsDisposed: false }) Widget.OnHidden(); }

    public void OnTick(DateTime nowUtc) { if (IsActive && Widget is { IsDisposed: false }) Widget.OnTick(nowUtc); }

    private void Rebuild()
    {
        var old = Widget;
        Widget = null;
        if (old != null)
        {
            if (!old.IsDisposed) old.OnHidden();
            old.Dispose();
        }

        if (!IsActive || CurrentKey is null) return;

        var def = _registry.Find(CurrentKey);
        // Pane cũ vẫn được nạp ngầm. Chỉ thẻ Board thật mới được theo dõi clipboard.
        if (def is null or Widgets.ClipboardHistory.ClipboardDefinition) return;

        string settingsKey = $"widget.{CurrentKey}.settings";
        var instance = new WidgetInstance
        {
            WidgetKey = CurrentKey,
            Size = def.DefaultSize,
            SettingsJson = _store.Get(settingsKey) ?? "{}"
        };

        var vm = _registry.Create(instance);
        if (vm is null) return;

        vm.SettingsChanged += w => _store.Set(settingsKey, w.Instance.SettingsJson);

        DesignWidth = def.DesignWidth;
        DesignHeight = def.DesignHeight;
        Widget = vm;

        if (_owner.WindowActive && !vm.IsDisposed) vm.OnShown();
    }
}