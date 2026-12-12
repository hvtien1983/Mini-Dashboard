using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Core;
using MiniDashboard.Helpers;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IThemeService _theme;
    private readonly LayoutViewModel _layout;
    private bool _suspend;

    public SettingsViewModel(IThemeService theme, LayoutViewModel layout)
    {
        _theme = theme;
        _layout = layout;
        LoadFromSaved();
    }

    public IReadOnlyList<ColorPreset> Presets => ThemePresets.All;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OpacityText))]
    private double _opacityPercent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ColorText))]
    private string _pendingHex = ThemePresets.DefaultHex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ColorText))]
    private ColorPreset? _selectedPreset;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPortrait))]
    [NotifyPropertyChangedFor(nameof(SplitHint))]
    private bool _isLandscape;

    [ObservableProperty]
    private bool _isSplit;

    [ObservableProperty]
    private bool _isDirty;

    public bool IsPortrait
    {
        get => !IsLandscape;
        set { if (value) IsLandscape = false; }   // chỉ xử lý khi được chọn
    }

    public string OpacityText => $"{OpacityInt}%";

    public string ColorText => SelectedPreset is { } p
        ? $"{p.Name} ({p.Hex})"
        : $"Màu hiện tại ({PendingHex})";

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

    private int OpacityInt => (int)Math.Round(OpacityPercent);

    private DisplayOrientation PendingOrientation =>
        IsLandscape ? DisplayOrientation.Landscape : DisplayOrientation.Portrait;

    partial void OnOpacityPercentChanged(double value) => OnPendingChanged();

    partial void OnPendingHexChanged(string value) => OnPendingChanged();

    partial void OnIsLandscapeChanged(bool value) => OnPendingChanged();

    partial void OnIsSplitChanged(bool value) => OnPendingChanged();

    partial void OnSelectedPresetChanged(ColorPreset? value)
    {
        if (_suspend || value is null) return;
        PendingHex = value.Hex;
    }

    private void OnPendingChanged()
    {
        if (_suspend) return;

        _theme.Apply(PendingHex, OpacityInt);                  // xem trước màu/độ trong suốt
        _layout.Preview(PendingOrientation, IsSplit);          // xem trước hướng/chia đôi

        IsDirty = !ColorMath.SameHex(PendingHex, _theme.Saved.BgHex)
                  || OpacityInt != _theme.Saved.OpacityPercent
                  || PendingOrientation != _layout.Saved.Orientation
                  || IsSplit != _layout.Saved.IsSplit;
    }

    private void LoadFromSaved()
    {
        _suspend = true;
        OpacityPercent = _theme.Saved.OpacityPercent;
        PendingHex = _theme.Saved.BgHex;
        SelectedPreset = ThemePresets.All.FirstOrDefault(p => ColorMath.SameHex(p.Hex, PendingHex));
        IsLandscape = _layout.Saved.Orientation == DisplayOrientation.Landscape;
        IsSplit = _layout.Saved.IsSplit;
        _suspend = false;
        IsDirty = false;
    }

    [RelayCommand]
    private void Save()
    {
        _theme.Save(PendingHex, OpacityInt);
        _layout.Commit(PendingOrientation, IsSplit);
        IsDirty = false;
    }

    [RelayCommand]
    private void Revert()
    {
        LoadFromSaved();
        _theme.Apply(_theme.Saved.BgHex, _theme.Saved.OpacityPercent);
        _layout.Preview(_layout.Saved.Orientation, _layout.Saved.IsSplit);
    }

    [RelayCommand]
    private void ResetDefault()
    {
        OpacityPercent = ThemePresets.DefaultOpacity;
        PendingHex = ThemePresets.DefaultHex;
        SelectedPreset = ThemePresets.All.FirstOrDefault(p => ColorMath.SameHex(p.Hex, ThemePresets.DefaultHex));
        IsLandscape = false;
        IsSplit = false;
    }
}
