using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Core;
using MiniDashboard.Models;
using MiniDashboard.Services;
using ThemePreset = MiniDashboard.Models.ThemePreset;
using ThemePresets = MiniDashboard.Models.ThemePresets;

namespace MiniDashboard.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IThemeService _theme;
    private readonly LayoutViewModel _layout;
    private bool _suspend;
    private string initialThemeId;
    private int initialOpacity;
    private bool initialIsLandscape;
    private bool initialIsSplit;
    private string initialLayoutMode;

    public SettingsViewModel(IThemeService theme, LayoutViewModel layout)
    {
        _theme = theme;
        _layout = layout;

        var current = new AppSettings
        {
            ThemeId = _theme.Saved.BgHex,
            BgOpacity = _theme.Saved.OpacityPercent
        };
        initialThemeId = ThemePresets.FindOrDefault(current.ThemeId).Id;
        initialOpacity = current.BgOpacity;
        initialLayoutMode = "board";

        LoadFromSaved();
    }

    public IReadOnlyList<ThemePreset> Themes => ThemePresets.All;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ColorText))]
    private ThemePreset _selectedTheme = ThemePresets.All[0];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OpacityText))]
    private int _bgOpacity = 100;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPortrait))]
    [NotifyPropertyChangedFor(nameof(SplitHint))]
    private bool _isLandscape;

    [ObservableProperty]
    private bool _isSplit;

    [ObservableProperty]
    private string _layoutMode = "board";

    [ObservableProperty]
    private bool _isDirty;

    public bool IsPortrait
    {
        get => !IsLandscape;
        set { if (value) IsLandscape = false; }
    }

    public bool IsSplitEnabled => LayoutMode == "pane";

    public bool IsPaneMode
    {
        get => LayoutMode == "pane";
        set { if (value) LayoutMode = "pane"; }
    }

    public bool IsBoardMode
    {
        get => LayoutMode == "board";
        set { if (value) LayoutMode = "board"; }
    }

    public string OpacityText => $"{BgOpacity}%";

    public string ColorText => SelectedTheme is { } p
        ? $"{p.Name} ({p.Id})"
        : string.Empty;

    public string OrientationHint
    {
        get
        {
            var (pw, ph) = LayoutMetrics.MinSize(DisplayOrientation.Portrait);
            var (lw, lh) = LayoutMetrics.MinSize(DisplayOrientation.Landscape);
            return $"Quy định kích thước tối thiểu khi kéo góc dưới cửa sổ: Dọc {pw}×{ph}, Ngang {lw}×{lh}.";
        }
    }

    public string SplitHint => IsLandscape
        ? "Hướng Ngang: chia Trái / Phải. Kéo thanh ngăn để đổi kích thước hai phần; chọn widget ở ô danh sách góc dưới trái mỗi phần."
        : "Hướng Dọc: chia Trên / Dưới. Kéo thanh ngăn để đổi kích thước hai phần; chọn widget ở ô danh sách góc dưới trái mỗi phần.";

    private DisplayOrientation PendingOrientation =>
        IsLandscape ? DisplayOrientation.Landscape : DisplayOrientation.Portrait;

    partial void OnSelectedThemeChanged(ThemePreset value)
    {
        if (_suspend || value is null) return;
        ApplyThemePreview();
        UpdateDirty();
    }

    partial void OnBgOpacityChanged(int value)
    {
        if (_suspend) return;
        ApplyThemePreview();
        UpdateDirty();
    }

    partial void OnIsLandscapeChanged(bool value) => OnLayoutChanged();

    partial void OnIsSplitChanged(bool value) => OnLayoutChanged();

    partial void OnLayoutModeChanged(string value)
    {
        if (_suspend) return;
        _layout.PreviewLayoutMode(value);
        UpdateDirty();
        OnPropertyChanged(nameof(IsSplitEnabled));
        OnPropertyChanged(nameof(IsPaneMode));
        OnPropertyChanged(nameof(IsBoardMode));
    }

    private void OnLayoutChanged()
    {
        if (_suspend) return;
        _layout.Preview(PendingOrientation, IsSplit);
        UpdateDirty();
    }

    private void ApplyThemePreview()
    {
        if (SelectedTheme is null) return;
        var themeService = (ThemeService)_theme;
        themeService.ApplyTheme(SelectedTheme.Id, BgOpacity);
    }

    private void UpdateDirty()
    {
        IsDirty = SelectedTheme is null
                  || !string.Equals(SelectedTheme.Id, initialThemeId, StringComparison.OrdinalIgnoreCase)
                  || BgOpacity != initialOpacity
                  || PendingOrientation != _layout.Saved.Orientation
                  || IsSplit != _layout.Saved.IsSplit
                  || LayoutMode != _layout.Saved.LayoutMode;
    }

    private void LoadFromSaved()
    {
        _suspend = true;
        SelectedTheme = ThemePresets.FindOrDefault(initialThemeId);
        BgOpacity = initialOpacity;
        IsLandscape = _layout.Saved.Orientation == DisplayOrientation.Landscape;
        IsSplit = _layout.Saved.IsSplit;
        LayoutMode = _layout.Saved.LayoutMode;
        initialIsLandscape = IsLandscape;
        initialIsSplit = IsSplit;
        initialLayoutMode = LayoutMode;
        _suspend = false;
        IsDirty = false;
    }

    [RelayCommand]
    private void Save()
    {
        _theme.Save(SelectedTheme.Id, BgOpacity);
        _layout.Commit(PendingOrientation, IsSplit);
        _layout.CommitLayoutMode(LayoutMode);
        initialThemeId = SelectedTheme.Id;
        initialOpacity = BgOpacity;
        initialIsLandscape = IsLandscape;
        initialIsSplit = IsSplit;
        initialLayoutMode = LayoutMode;
        IsDirty = false;
    }

    [RelayCommand]
    private void Cancel() => RevertToInitial();

    [RelayCommand]
    private void Revert() => RevertToInitial();

    private void RevertToInitial()
    {
        _suspend = true;
        SelectedTheme = ThemePresets.FindOrDefault(initialThemeId);
        BgOpacity = initialOpacity;
        IsLandscape = initialIsLandscape;
        IsSplit = initialIsSplit;
        LayoutMode = initialLayoutMode;
        _suspend = false;
        IsDirty = false;

        var themeService = (ThemeService)_theme;
        themeService.ApplyTheme(initialThemeId, initialOpacity);
        _layout.Preview(_layout.Saved.Orientation, _layout.Saved.IsSplit);
        _layout.PreviewLayoutMode(_layout.Saved.LayoutMode);
    }

    [RelayCommand]
    private void ResetDefault()
    {
        BgOpacity = 100;
        SelectedTheme = ThemePresets.All[0];
        IsLandscape = false;
        IsSplit = false;
        LayoutMode = "board";
    }
}
