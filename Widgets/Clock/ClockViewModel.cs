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

    [ObservableProperty]
    private string _timeText = "";

    [ObservableProperty]
    private string _dateText = "";

    public ClockViewModel(WidgetInstance instance) : base(instance)
    {
        Update(DateTime.UtcNow);
    }

    public override void OnShown() => Update(DateTime.UtcNow);

    public override void OnTick(DateTime nowUtc) => Update(nowUtc);

    private void Update(DateTime nowUtc)
    {
        var local = nowUtc.ToLocalTime();
        string fmt = Settings.GetText(ClockDefinition.TimeType) == "24"
            ? (ShowSeconds ? "HH:mm:ss" : "HH:mm")
            : (ShowSeconds ? "h:mm:ss tt" : "h:mm tt");
        TimeText = local.ToString(fmt, CultureInfo.InvariantCulture);
        DateText = local.ToString("dddd, dd/MM/yyyy", Vi);
    }

    public bool IsAnalog => Settings.GetText(ClockDefinition.Face) == "analog";
    public bool IsDigital => !IsAnalog;
    public bool ShowSeconds => Settings.GetText(ClockDefinition.TimeFormat) == "hh:mm:ss";

    protected override void OnSettingChanged(string name)
    {
        OnPropertyChanged(nameof(IsAnalog));
        OnPropertyChanged(nameof(IsDigital));
        OnPropertyChanged(nameof(ShowSeconds));
        Update(DateTime.UtcNow);
    }

    [RelayCommand]
    private void ToggleAnalog() => Settings.Set(ClockDefinition.Face, IsAnalog ? "digital" : "analog");
}
