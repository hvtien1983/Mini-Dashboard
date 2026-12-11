using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.EntityFrameworkCore;
using MiniDashboard.Data;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IDbContextFactory<AppDbContext> _factory;
    private readonly WidgetRegistry _registry;
    private bool _windowActive = true;

    public ObservableCollection<PageViewModel> Pages { get; } = new();

    [ObservableProperty]
    private PageViewModel? _selectedPage;

    public MainViewModel(IDbContextFactory<AppDbContext> factory, WidgetRegistry registry, ITickService tick)
    {
        _factory = factory;
        _registry = registry;
        tick.Tick += now => SelectedPage?.OnTick(now);
        Load();
    }

    public void SetWindowActive(bool active)
    {
        if (_windowActive == active) return;
        _windowActive = active;
        if (active) SelectedPage?.OnShown();
        else SelectedPage?.OnHidden();
    }

    private void Load()
    {
        using var db = _factory.CreateDbContext();
        var pages = db.Pages.Include(p => p.Widgets).OrderBy(p => p.SortOrder).ToList();

        foreach (var p in pages)
        {
            var pvm = new PageViewModel(p.Id, p.Title, p.Icon);
            foreach (var w in p.Widgets.OrderBy(w => w.SortOrder))
            {
                var vm = _registry.Create(w);
                if (vm != null) pvm.Widgets.Add(vm);
            }
            Pages.Add(pvm);
        }

        SelectedPage = Pages.FirstOrDefault();
    }

    partial void OnSelectedPageChanged(PageViewModel? oldValue, PageViewModel? newValue)
    {
        oldValue?.OnHidden();
        if (_windowActive) newValue?.OnShown();
    }
}
