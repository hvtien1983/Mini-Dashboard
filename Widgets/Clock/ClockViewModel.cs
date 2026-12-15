using MiniDashboard.Controls;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Core;
using MiniDashboard.Models;
using CommunityToolkit.Mvvm.Input;

namespace MiniDashboard.Widgets.Clock;

public partial class ClockViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private readonly ClockSettings _settings;

    [ObservableProperty]
    private string _timeText = "";

    [ObservableProperty]
    private string _dateText = "";

    public ClockViewModel(WidgetInstance instance) : base(instance)
    {
        IsAnalog = GetSettings<ClockSettings>().UseAnalog;
        _settings = GetSettings<ClockSettings>();
        Update(DateTime.UtcNow);
    }

    public override void OnShown() => Update(DateTime.UtcNow);

    public override void OnTick(DateTime nowUtc) => Update(nowUtc);

    private void Update(DateTime nowUtc)
    {
        var local = nowUtc.ToLocalTime();
        string fmt = _settings.Use24Hour
            ? (_settings.ShowSeconds ? "HH:mm:ss" : "HH:mm")
            : (_settings.ShowSeconds ? "h:mm:ss tt" : "h:mm tt");
        TimeText = local.ToString(fmt, CultureInfo.InvariantCulture);
        DateText = local.ToString("dddd, dd/MM/yyyy", Vi);
    }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDigital))]
    private bool _isAnalog;

    public bool IsDigital => !IsAnalog;

    [RelayCommand]
    private void ToggleAnalog()
    {
        IsAnalog = !IsAnalog;
        var s = GetSettings<ClockSettings>();
        s.UseAnalog = IsAnalog;
        SaveSettings(s);
    }
}
