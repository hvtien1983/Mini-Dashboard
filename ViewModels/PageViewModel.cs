using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Core;

namespace MiniDashboard.ViewModels;

public class PageViewModel : ObservableObject
{
    public PageViewModel(Guid id, string title, string icon)
    {
        Id = id;
        Title = title;
        Icon = icon;
    }

    public Guid Id { get; }
    public string Title { get; }
    public string Icon { get; }
    public ObservableCollection<WidgetViewModelBase> Widgets { get; } = new();

    public void OnShown()
    {
        foreach (var w in Widgets) w.OnShown();
    }

    public void OnHidden()
    {
        foreach (var w in Widgets) w.OnHidden();
    }

    public void OnTick(DateTime nowUtc)
    {
        foreach (var w in Widgets) w.OnTick(nowUtc);
    }
}