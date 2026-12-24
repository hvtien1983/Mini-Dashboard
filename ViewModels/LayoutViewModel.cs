using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Core;
using MiniDashboard.Models;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public readonly record struct LayoutSnapshot(DisplayOrientation Orientation, bool IsSplit, string LayoutMode);

public partial class LayoutViewModel : ObservableObject
{
    private const string KeyOrientation = "layout.orientation";
    private const string KeySplit = "layout.split";
    private const string KeyRatio = "layout.ratio";
    private const string KeyPane1 = "layout.pane1";
    private const string KeyPane2 = "layout.pane2";
    private const string KeyLayoutMode = "layout.mode";

    private readonly IAppSettingsStore _store;
    private readonly WidgetRegistry _registry;
    private bool _windowActive = true;
    private bool _loading;

    public LayoutViewModel(IAppSettingsStore store, WidgetRegistry registry, ITickService tick)
    {
        _store = store;
        _registry = registry;
        Pane1 = new PaneViewModel(this, registry, store);
        Pane2 = new PaneViewModel(this, registry, store);
        tick.Tick += now =>
        {
            Pane1.OnTick(now);
            Pane2.OnTick(now);
        };
    }

    public PaneViewModel Pane1 { get; }
    public PaneViewModel Pane2 { get; }

    public bool WindowActive => _windowActive;

    public LayoutSnapshot Saved { get; private set; } = new(DisplayOrientation.Portrait, false, "board");

    public bool IsLandscape => Orientation == DisplayOrientation.Landscape;

    [ObservableProperty]
    private DisplayOrientation _orientation = DisplayOrientation.Portrait;

    [ObservableProperty]
    private bool _isSplit;

    [ObservableProperty]
    private double _splitRatio = 0.5;

    [ObservableProperty]
    private string _layoutMode = "board";

    public bool IsBoardMode => LayoutMode == "board";

    partial void OnOrientationChanged(DisplayOrientation value) => OnPropertyChanged(nameof(IsLandscape));

    partial void OnIsSplitChanged(bool value)
    {
        if (!_loading) ApplyPane2();
    }

    partial void OnLayoutModeChanged(string value)
    {
        OnPropertyChanged(nameof(IsBoardMode));
    }

    public void Load()
    {
        _loading = true;

        var orientation = _store.Get(KeyOrientation) == nameof(DisplayOrientation.Landscape)
            ? DisplayOrientation.Landscape
            : DisplayOrientation.Portrait;
        bool split = _store.Get(KeySplit) == "true";
        double ratio = double.TryParse(_store.Get(KeyRatio), NumberStyles.Float, CultureInfo.InvariantCulture, out var r)
            ? Math.Clamp(r, 0.2, 0.8)
            : 0.5;
        string layoutMode = _store.Get(KeyLayoutMode) ?? "board";
        if (layoutMode == "pane") layoutMode = "board";

        Saved = new LayoutSnapshot(orientation, split, layoutMode);
        Orientation = orientation;
        SplitRatio = ratio;
        IsSplit = split;
        LayoutMode = layoutMode;

        string? k1 = ValidKey(_store.Get(KeyPane1)) ?? _registry.All.FirstOrDefault()?.Key;
        Pane1.SetWidget(k1);
        Pane2.Remember(ValidKey(_store.Get(KeyPane2)));

        _loading = false;
        ApplyPane2();
    }

    public void Preview(DisplayOrientation orientation, bool split)
    {
        Orientation = orientation;
        IsSplit = split;
    }

    public void PreviewLayoutMode(string layoutMode)
    {
        LayoutMode = layoutMode;
    }

    public void Commit(DisplayOrientation orientation, bool split)
    {
        Preview(orientation, split);
        _store.Set(KeyOrientation, orientation.ToString());
        _store.Set(KeySplit, split ? "true" : "false");
        Saved = new LayoutSnapshot(orientation, split, LayoutMode);
        PersistPanes();
    }

    public void CommitLayoutMode(string layoutMode)
    {
        PreviewLayoutMode(layoutMode);
        _store.Set(KeyLayoutMode, layoutMode);
        Saved = new LayoutSnapshot(Saved.Orientation, Saved.IsSplit, layoutMode);
    }

    public void PersistRatio() =>
        _store.Set(KeyRatio, SplitRatio.ToString("0.####", CultureInfo.InvariantCulture));

    public void SetWindowActive(bool active)
    {
        _windowActive = active;
        if (active)
        {
            Pane1.OnShown();
            Pane2.OnShown();
        }
        else
        {
            Pane1.OnHidden();
            Pane2.OnHidden();
        }
    }

    internal void UserPickedWidget(PaneViewModel pane, string key)
    {
        var other = ReferenceEquals(pane, Pane1) ? Pane2 : Pane1;
        var def = _registry.Find(key);

        if (def is not null && !def.AllowMultiple && other.IsActive && other.CurrentKey == key)
            other.SetWidget(pane.CurrentKey);

        pane.SetWidget(key);
        PersistPanes();
    }

    private void ApplyPane2()
    {
        if (!IsSplit)
        {
            Pane2.Deactivate();
            return;
        }

        string? key = Pane2.CurrentKey;
        bool duplicateNotAllowed =
            key is not null && key == Pane1.CurrentKey && !(_registry.Find(key)?.AllowMultiple ?? false);

        if (ValidKey(key) is null || duplicateNotAllowed)
            key = PickDefaultForPane2();

        Pane2.Activate(key);
    }

    private string? PickDefaultForPane2()
    {
        var other = _registry.All.FirstOrDefault(d => d.Key != Pane1.CurrentKey);
        if (other != null) return other.Key;

        var same = Pane1.CurrentKey is null ? null : _registry.Find(Pane1.CurrentKey);
        return same is { AllowMultiple: true } ? same.Key : null;
    }

    private string? ValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && _registry.Find(key) is not null ? key : null;

    private void PersistPanes()
    {
        _store.Set(KeyPane1, Pane1.CurrentKey ?? "");
        _store.Set(KeyPane2, Pane2.CurrentKey ?? "");
    }
}