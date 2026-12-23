using System.Windows;
using MiniDashboard.Core;
using MiniDashboard.Helpers;
using MiniDashboard.ViewModels;
using MiniDashboard.Views;

namespace MiniDashboard.Services;

public sealed class DesktopHostService : IDisposable
{
    private readonly Dictionary<Guid, DesktopWidgetWindow> _windows = new();
    private int _offsetIndex;

    public bool IsOnDesktop(Guid cardId) => _windows.ContainsKey(cardId);

    private void UpdateKeepAlive()
    {
        var tick = App.Services?.GetService(typeof(ITickService)) as ITickService;
        if (tick is not null)
            tick.KeepAlive = _windows.Count > 0;
    }

    public void SendToDesktop(BoardCardViewModel card)
    {
        if (_windows.ContainsKey(card.Id)) return;
        var widget = card.Widget;
        if (widget is null || widget.IsDisposed) return;

        widget.OnShown();
        var window = new DesktopWidgetWindow(widget, card);
        _offsetIndex++;
        int idx = _offsetIndex;
        var area = SystemParameters.WorkArea;
        window.Left = area.Left + 20 + (idx % 5) * 40;
        window.Top = area.Top + 20 + (idx % 5) * 40;
        window.Width = Math.Max(220, card.DesignWidth);
        window.Height = Math.Max(180, card.CardHeight);
        window.Closed += (_, _) => ReturnToDashboard(card.Id);
        _windows[card.Id] = window;
        card.IsOnDesktop = true;
        UpdateKeepAlive();
        window.Show();
    }

public void ReturnToDashboard(Guid cardId)
{
    if (!_windows.TryGetValue(cardId, out var window)) return;
    _windows.Remove(cardId);
    window.Closed -= (_, _) => { };
    try { window.Close(); } catch { }
    var board = App.Services?.GetService(typeof(ViewModels.MainViewModel)) as ViewModels.MainViewModel;
    var card = board?.Board?.Cards.FirstOrDefault(c => c.Id == cardId);
    if (card is not null) card.IsOnDesktop = false;
    UpdateKeepAlive();
}

    public void ReturnAll(IEnumerable<BoardCardViewModel> cards)
    {
        foreach (var c in cards.ToList()) ReturnToDashboard(c.Id);
        foreach (var c in cards) c.IsOnDesktop = false;
    }

    public void CloseAll()
    {
        foreach (var w in _windows.Values.ToList())
        {
            try { w.Close(); } catch { }
        }
        _windows.Clear();
        UpdateKeepAlive();
    }

    public void Dispose() => CloseAll();
}
