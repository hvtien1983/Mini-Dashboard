using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Text.Json;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Core;
using MiniDashboard.Models;
using MiniDashboard.Services;

namespace MiniDashboard.ViewModels;

public partial class BoardViewModel : ObservableObject, IDisposable
{
    public ObservableCollection<BoardCardViewModel> Cards { get; } = new();

    public ObservableCollection<IWidgetDefinition> AvailableWidgets { get; } = new();

    [ObservableProperty] private bool _hasAvailableWidgets;

    private readonly WidgetRegistry _registry;
    private readonly IAppSettingsStore _store;
    private readonly ITickService _tick;
    private readonly DispatcherTimer _debounce;
    private CancellationTokenSource? _loadCts;
    private Task? _loadTask;
    private bool _dirty;
    private bool _disposed;
    private bool _loaded;
    private Guid? _dragPreviewId;
    private bool _previewActive;
    private const string WidgetSettingsKey = "board.widgetSettings";
    private Dictionary<Guid, string> _widgetSettings = new();
    private readonly DesktopHostService? _desktop;

    public BoardViewModel(WidgetRegistry registry, IAppSettingsStore store, ITickService tick)
    {
        _registry = registry;
        _store = store;
        _tick = tick;
        _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _debounce.Tick += (_, _) => { _debounce.Stop(); Flush(); };
        Cards.CollectionChanged += OnCardsChanged;
        _tick.Tick += OnTick;
        RefreshAvailableWidgets();
        _desktop = App.Services?.GetService(typeof(DesktopHostService)) as DesktopHostService;
        _desktop?.SetBoardViewModel(this);
    }

    public List<BoardLayoutItem> CreateDefaultLayout()
    {
        var list = new List<BoardLayoutItem>();
        foreach (var def in _registry.All)
        {
            list.Add(new BoardLayoutItem(Guid.NewGuid(), def.Key, BoardMetrics.For(def.DefaultSize), 1));
        }
        return list;
    }

    public void Load()
    {
        // Đã nạp (hoặc đang nạp) cho lần vào Board này thì không nạp lại:
        // gọi Load lặp sẽ hủy CancellationToken của phiên trước giữa chừng
        // và tạo lại toàn bộ widget từ đầu.
        if (_loaded) return;
        _loaded = true;
        _disposed = false;
        _loadCts?.Cancel();
        if (_loadTask is { IsCompleted: true }) _loadCts?.Dispose();
        _loadCts = new CancellationTokenSource();

        _desktop?.ReturnAll(Cards);
foreach (var existing in Cards.ToList()) existing.Widget?.Dispose();
Cards.Clear();

        var json = _store.Get("board.layout");
        List<BoardLayoutItem>? items = null;
        if (!string.IsNullOrWhiteSpace(json))
        {
            try { items = JsonSerializer.Deserialize<List<BoardLayoutItem>>(json); }
            catch { items = null; }
        }
        if (items is null || items.Count == 0) items = CreateDefaultLayout();

        _widgetSettings = LoadWidgetSettings();

        foreach (var item in items)
        {
            var def = _registry.Find(item.WidgetKey);
            if (def is null) continue;
            Cards.Add(new BoardCardViewModel(item.Id, def.DisplayName, item.WidgetKey, def.DesignWidth, def.DesignHeight, item.CardHeight, item.ColumnSpan, item.IsOnDesktop, item.DesktopLeft, item.DesktopTop, item.DesktopWidth, item.DesktopHeight));
        }

        RefreshAvailableWidgets();

        _loadTask = LoadWidgetsAsync(_loadCts.Token);
    }

    private async Task LoadWidgetsAsync(CancellationToken token)
    {
        try
        {
            await Dispatcher.Yield(DispatcherPriority.ContextIdle);

            foreach (var card in Cards.ToList())
            {
                if (token.IsCancellationRequested || _disposed) break;
                if (!Cards.Contains(card)) continue;
                if (card.Widget is not null || card.IsLoadFailed) continue;

                try
                {
                    var instance = NewInstance(card);
                    var vm = _registry.Create(instance);
                    if (token.IsCancellationRequested || _disposed)
                    {
                        // Phiên nạp đã bị thay thế/hủy trong lúc Create:
                        // hủy widget vừa tạo (tránh mồ côi) và dừng hẳn phiên này.
                        vm?.Dispose();
                        break;
                    }
                    if (!Cards.Contains(card))
                    {
                        vm?.Dispose();
                        continue;
                    }
                    if (vm is null) card.IsLoadFailed = true;
                    else
                    {
                        AttachWidget(card, vm);
                        if (card.IsOnDesktop)
                        {
                            _desktop?.SendToDesktop(card);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Board: không tải được widget '{card.WidgetKey}': {ex}");
                    if (!token.IsCancellationRequested && !_disposed && Cards.Contains(card))
                        card.IsLoadFailed = true;
                }

                if (token.IsCancellationRequested || _disposed) break;
                await Dispatcher.Yield(DispatcherPriority.Background);
            }
        }
        catch (OperationCanceledException)
        {
            // Phiên nạp này đã bị hủy bởi Dispose/Load mới: dừng hẳn, không nạp lại.
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Board: lỗi khi nạp widget: {ex}");
        }
    }

    public void MoveCard(Guid cardId, int newIndex)
    {
        if (Cards.Count <= 1) return;
        int oldIndex = -1;
        for (int i = 0; i < Cards.Count; i++)
        {
            if (Cards[i].Id == cardId) { oldIndex = i; break; }
        }
        if (oldIndex < 0) return;
        newIndex = Math.Clamp(newIndex, 0, Cards.Count - 1);
        if (newIndex == oldIndex) return;
        Cards.Move(oldIndex, newIndex);
        ScheduleSave();
    }

    public void BeginDragPreview(Guid draggedCardId)
    {
        var card = Cards.FirstOrDefault(c => c.Id == draggedCardId);
        if (card is null) return;
        card.IsBeingDragged = true;
        _dragPreviewId = draggedCardId;
        _previewActive = true;
    }

    public void UpdateDragPreview(int insertIndex)
    {
        var dragged = _dragPreviewId is { } id ? Cards.FirstOrDefault(c => c.Id == id) : null;
        if (dragged is null) return;

        insertIndex = Math.Clamp(insertIndex, 0, Cards.Count);

        var placeholder = Cards.FirstOrDefault(c => c.IsPlaceholder);
        if (placeholder is null)
        {
            placeholder = new BoardCardViewModel(Guid.NewGuid(), "__placeholder__", $"__placeholder__{dragged.Id}",
                dragged.DesignWidth, dragged.DesignHeight, dragged.CardHeight, dragged.ColumnSpan)
            {
                IsPlaceholder = true,
                IsLoadFailed = true
            };
            Cards.Insert(insertIndex, placeholder);
        }
        else
        {
            placeholder.CardHeight = dragged.CardHeight;
            placeholder.ColumnSpan = dragged.ColumnSpan;
            int oldIndex = Cards.IndexOf(placeholder);
            if (oldIndex != insertIndex)
                Cards.Move(oldIndex, insertIndex);
        }
    }

    public void EndDragPreview(bool commit, int finalInsertIndex)
    {
        var did = _dragPreviewId;

        var placeholder = Cards.FirstOrDefault(c => c.IsPlaceholder);
        if (placeholder is not null)
        {
            placeholder.Widget?.Dispose();
            Cards.Remove(placeholder);
        }

        _dragPreviewId = null;
        _previewActive = false;

        var dragged = did is { } id ? Cards.FirstOrDefault(c => c.Id == id) : null;
        if (dragged is not null)
            dragged.IsBeingDragged = false;

        if (commit && did is { })
            MoveCard(did.Value, finalInsertIndex);
    }

    [RelayCommand]
    public void RemoveCard(BoardCardViewModel card)
    {
        card.Widget?.Dispose();
        Cards.Remove(card);
        _widgetSettings.Remove(card.Id);
        ScheduleSave();
    }

    [RelayCommand]
    public void AddWidget(IWidgetDefinition def)
    {
        if (def is null) return;
        var card = new BoardCardViewModel(Guid.NewGuid(), def.DisplayName, def.Key, def.DesignWidth, def.DesignHeight, BoardMetrics.For(def.DefaultSize), 1);
        Cards.Add(card);

        try
        {
            var instance = NewInstance(card);
            var vm = _registry.Create(instance);
            if (vm is null) card.IsLoadFailed = true;
            else AttachWidget(card, vm);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Board: không tạo được widget '{def.Key}': {ex}");
            card.IsLoadFailed = true;
        }

        ScheduleSave();
    }

    private void OnCardsChanged(object? sender, NotifyCollectionChangedEventArgs e) => RefreshAvailableWidgets();

    private void RefreshAvailableWidgets()
    {
        var existing = new HashSet<string>(Cards.Select(c => c.WidgetKey), StringComparer.OrdinalIgnoreCase);
        AvailableWidgets.Clear();
        foreach (var def in _registry.All)
        {
            if (!existing.Contains(def.Key))
                AvailableWidgets.Add(def);
        }
        HasAvailableWidgets = AvailableWidgets.Count > 0;
    }

    public void ScheduleSave()
    {
        if (_previewActive) return;
        _dirty = true;
        _debounce.Stop();
        _debounce.Start();
    }

    private void Flush()
    {
        if (_previewActive) return;
        if (!_dirty) return;

        var items = Cards.Select(c => new BoardLayoutItem(c.Id, c.WidgetKey, c.CardHeight, c.ColumnSpan, c.IsOnDesktop, c.DesktopLeft, c.DesktopTop, c.DesktopWidth, c.DesktopHeight)).ToList();
        _store.Set("board.layout", JsonSerializer.Serialize(items));

        // Chỉ giữ settings của các thẻ còn trên Board (thẻ đã gỡ thì bỏ).
        var alive = Cards.Select(c => c.Id).ToHashSet();
        foreach (var id in _widgetSettings.Keys.Where(k => !alive.Contains(k)).ToList())
            _widgetSettings.Remove(id);
        _store.Set(WidgetSettingsKey, JsonSerializer.Serialize(_widgetSettings));

        _dirty = false;
    }

    private Dictionary<Guid, string> LoadWidgetSettings()
    {
        var json = _store.Get(WidgetSettingsKey);
        if (string.IsNullOrWhiteSpace(json)) return new Dictionary<Guid, string>();
        try { return JsonSerializer.Deserialize<Dictionary<Guid, string>>(json) ?? new Dictionary<Guid, string>(); }
        catch { return new Dictionary<Guid, string>(); }
    }

    private WidgetInstance NewInstance(BoardCardViewModel card) => new()
    {
        WidgetKey = card.WidgetKey,
        Size = _registry.Find(card.WidgetKey)?.DefaultSize ?? WidgetSize.Normal,
        SettingsJson = _widgetSettings.TryGetValue(card.Id, out var json) && !string.IsNullOrWhiteSpace(json)
            ? json
            : "{}"
    };

    private void AttachWidget(BoardCardViewModel card, WidgetViewModelBase vm)
    {
        card.Widget = vm;
        vm.SettingsChanged += w => OnWidgetSettingsChanged(card.Id, w);
    }

    private void OnWidgetSettingsChanged(Guid cardId, WidgetViewModelBase widget)
    {
        // Bỏ qua tín hiệu muộn từ widget đã hủy hoặc thẻ đã gỡ.
        if (_disposed || widget.IsDisposed) return;
        if (!Cards.Any(c => c.Id == cardId && !c.IsPlaceholder)) return;

        _widgetSettings[cardId] = widget.Instance.SettingsJson;
        _dirty = true;     // đặt thủ công: nếu đang kéo thả thì ScheduleSave không đặt cờ này
        ScheduleSave();    // gom 500ms; khi đang kéo thả, việc ghi hoãn tới lần lưu kế tiếp hoặc khi Dispose
    }

    private void OnTick(DateTime nowUtc)
    {
        foreach (var card in Cards)
        {
            if (card.Widget is { IsDisposed: false })
                card.Widget.OnTick(nowUtc);
        }
    }

    public void Dispose()
    {
        if (_disposed && !_loaded) return;
        _loaded = false;
        _disposed = true;
        _tick.Tick -= OnTick;
        _loadCts?.Cancel();
        _debounce.Stop();
        if (_dirty) Flush();
_desktop?.ReturnAll(Cards);
foreach (var c in Cards) c.Widget?.Dispose();
        Cards.Clear();
    }
}
