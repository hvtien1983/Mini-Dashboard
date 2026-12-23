using MiniDashboard.Core;
using MiniDashboard.Models;
using MiniDashboard.Services;
using MiniDashboard.ViewModels;
using MiniDashboard.Views;
using MiniDashboard.Widgets.Clock;

namespace MiniDashboard.Services;

public sealed class DesktopHostService
{
    private readonly WidgetRegistry _registry;
    private readonly ITickService _tick;
    private DesktopWidgetWindow? _window;
    private WidgetViewModelBase? _widget;

    public DesktopHostService(WidgetRegistry registry, ITickService tick)
    {
        _registry = registry;
        _tick = tick;
    }

    public void ToggleClock()
    {
        if (_window is not null)
        {
            Close();
            return;
        }
        var def = _registry.Find("clock");
        if (def is null) return;
        var instance = new WidgetInstance { WidgetKey = "clock", Size = def.DefaultSize, SettingsJson = "{}" };
        var vm = _registry.Create(instance);
        if (vm is null) return;
        _widget = vm;
        _widget.OnShown();
        _tick.Tick += OnTick;
        _window = new DesktopWidgetWindow(vm);
        _window.Closed += (_, _) => Close();
        _window.Show();
    }

    private void OnTick(DateTime nowUtc)
    {
        if (_widget is { IsDisposed: false }) _widget.OnTick(nowUtc);
    }

    public void Close()
    {
        if (_window is null) return;
        _tick.Tick -= OnTick;
        if (_widget is not null)
        {
            _widget.OnHidden();
            _widget.Dispose();
            _widget = null;
        }
        var w = _window;
        _window = null;
        w.Closed -= (_, _) => { };
        w.Close();
    }
}

