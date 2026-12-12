using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Helpers;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly IThemeService _theme;
    private bool _suspend;

    public SettingsViewModel(IThemeService theme)
    {
        _theme = theme;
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
    private bool _isDirty;

    public string OpacityText => $"{OpacityInt}%";

    public string ColorText => SelectedPreset is { } p
        ? $"{p.Name} ({p.Hex})"
        : $"Màu hiện tại ({PendingHex})";

    private int OpacityInt => (int)Math.Round(OpacityPercent);

    partial void OnOpacityPercentChanged(double value) => OnPendingChanged();

    partial void OnPendingHexChanged(string value) => OnPendingChanged();

    partial void OnSelectedPresetChanged(ColorPreset? value)
    {
        if (_suspend || value is null) return;
        PendingHex = value.Hex;
    }

    private void OnPendingChanged()
    {
        if (_suspend) return;
        _theme.Apply(PendingHex, OpacityInt);   // xem trước ngay
        IsDirty = !ColorMath.SameHex(PendingHex, _theme.Saved.BgHex)
                  || OpacityInt != _theme.Saved.OpacityPercent;
    }

    private void LoadFromSaved()
    {
        _suspend = true;
        OpacityPercent = _theme.Saved.OpacityPercent;
        PendingHex = _theme.Saved.BgHex;
        SelectedPreset = ThemePresets.All.FirstOrDefault(p => ColorMath.SameHex(p.Hex, PendingHex));
        _suspend = false;
        IsDirty = false;
    }

    [RelayCommand]
    private void Save()
    {
        _theme.Save(PendingHex, OpacityInt);
        IsDirty = false;
    }

    [RelayCommand]
    private void Revert()
    {
        LoadFromSaved();
        _theme.Apply(_theme.Saved.BgHex, _theme.Saved.OpacityPercent);
    }

    [RelayCommand]
    private void ResetDefault()
    {
        OpacityPercent = ThemePresets.DefaultOpacity;
        PendingHex = ThemePresets.DefaultHex;
        SelectedPreset = ThemePresets.All.FirstOrDefault(p => ColorMath.SameHex(p.Hex, ThemePresets.DefaultHex));
    }
}
