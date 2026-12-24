using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Helpers;

namespace MiniDashboard.ViewModels;

public sealed class DesktopSettingsViewModel : ObservableObject
{
    public bool AutoStartEnabled
    {
        get => AutoStart.IsEnabled;
        set { AutoStart.Set(value); OnPropertyChanged(); }
    }

    public bool GlassEnabled
    {
        get => GlassBackdrop.GlobalEnabled;
        set { GlassBackdrop.GlobalEnabled = value; OnPropertyChanged(); }
    }

    public int Clarity
    {
        get => GlassBackdrop.Clarity;
        set { GlassBackdrop.Clarity = value; OnPropertyChanged(); }
    }

    public int PanelLevel
    {
        get => GlassBackdrop.PanelLevel;
        set { GlassBackdrop.PanelLevel = value; OnPropertyChanged(); }
    }

    public int Frame
    {
        get => GlassBackdrop.Frame;
        set { GlassBackdrop.Frame = value; OnPropertyChanged(); }
    }
}