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
    private bool _closingAll;
    private bool _shuttingDown;
    public void PrepareShutdown() => _shuttingDown = true;
    private BoardViewModel? _board;

    public bool IsOnDesktop(Guid cardId) => _windows.ContainsKey(cardId);

    public void SetBoardViewModel(BoardViewModel board) => _board = board;

    private void UpdateKeepAlive()
    {
        var tick = App.Services?.GetService(typeof(ITickService)) as ITickService;
        if (tick is not null)
            tick.KeepAlive = _windows.Count > 0;
    }

    private void ScheduleSave()
    {
        _board?.ScheduleSave();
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

        var def = (App.Services?.GetService(typeof(WidgetRegistry)) as WidgetRegistry)?.Find(card.WidgetKey);
        if (def is not null)
        {
            window.MinWidth = def.MinDesktopWidth;
            window.MinHeight = def.MinDesktopHeight;
        }

        // Cỡ đã lưu từ trước có thể nhỏ hơn cỡ tối thiểu
        double w = Math.Max(window.MinWidth, card.DesktopWidth > 0 ? card.DesktopWidth : card.DesignWidth);
        double h = Math.Max(window.MinHeight, card.DesktopHeight > 0 ? card.DesktopHeight : Math.Max(180, card.CardHeight));
        window.Width = w;
        window.Height = h;

        if (card.DesktopLeft != 0 || card.DesktopTop != 0)
        {
            var rect = new Rect(card.DesktopLeft, card.DesktopTop, w, h);
            if (ScreenBounds.IsVisible(rect))
            {
                window.Left = card.DesktopLeft;
                window.Top = card.DesktopTop;
            }
            else
            {
                ScreenBounds.CenterOnPrimary(window);
            }
        }
        else
        {
            var area = SystemParameters.WorkArea;
            window.Left = area.Left + 20 + (idx % 5) * 40;
            window.Top = area.Top + 20 + (idx % 5) * 40;
        }

        void Persist()
        {
            card.DesktopLeft = window.Left;
            card.DesktopTop = window.Top;
            card.DesktopWidth = window.Width;
            card.DesktopHeight = window.Height;
            ScheduleSave();
        }
        window.LocationChanged += (_, _) => Persist();
        window.SizeChanged += (_, _) => Persist();

        window.Closed += (_, _) =>
        {
            if (_closingAll)
            {
                _windows.Remove(card.Id);
                UpdateKeepAlive();
                return;
            }
            ReturnToDashboard(card.Id);
        };
        _windows[card.Id] = window;
        card.IsOnDesktop = true;
        ScheduleSave();UpdateKeepAlive();
        GlassBackdrop.Attach(window, card.Id);
        window.Show();
    }

    public void ReturnToDashboard(Guid cardId)
    {
        if (_shuttingDown) return;
        if (!_windows.TryGetValue(cardId, out var window)) return;
        _windows.Remove(cardId);
        window.Closed -= (_, _) => { };
        try { window.Close(); } catch { }
        var card = _board?.Cards.FirstOrDefault(c => c.Id == cardId);
        if (card is not null)
        {
            card.IsOnDesktop = false;
            ScheduleSave();
        }
        UpdateKeepAlive();
    }

    public void ReturnAll(IEnumerable<BoardCardViewModel> cards)
    {
        if (_shuttingDown || _windows.Count == 0) return;
        foreach (var c in cards.ToList())
        {
            if (_windows.ContainsKey(c.Id)) ReturnToDashboard(c.Id);
            else c.IsOnDesktop = false;
        }
        ScheduleSave();
    }

    public void CloseAll()
    {
        // Khi thoát, hàm này chạy lần hai từ Dispose, lúc App.Services đã bị huỷ
        if (_windows.Count == 0) return;
        _closingAll = true;
        foreach (var w in _windows.Values.ToList())
        {
            try { w.Close(); } catch { }
        }
        _windows.Clear();
        UpdateKeepAlive();
        _closingAll = false;
    }

    public void Dispose() => CloseAll();
}
