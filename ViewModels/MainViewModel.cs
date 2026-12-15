using CommunityToolkit.Mvvm.ComponentModel;

namespace MiniDashboard.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public MainViewModel(LayoutViewModel layout) => Layout = layout;

    public LayoutViewModel Layout { get; }

    public void SetWindowActive(bool active) => Layout.SetWindowActive(active);
}