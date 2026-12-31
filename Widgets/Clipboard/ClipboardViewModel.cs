using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.ClipboardHistory;

public sealed class ClipRow : ObservableObject
{
    public ClipboardViewModel Owner { get; }
    public Clip Item { get; private set; }
    public bool Pinned { get; }
    public System.Windows.Media.Imaging.BitmapSource? Thumbnail => Item.Image?.Thumbnail;
    public string PinLabel => Pinned ? "Bỏ ghim" : "Ghim";
    public string Title { get; private set; } = "";
    public string Detail { get; private set; } = "";
    public bool HasDetail => Detail.Length != 0;
    public string Hint { get; private set; } = "";
    public string Label => HasDetail ? $"{Title}, {Detail}" : Title;
    public string Time { get; private set; } = "";

    internal ClipRow(ClipboardViewModel owner, Clip item, bool pinned)
    {
        Owner = owner;
        Pinned = pinned;
        Item = item;
        Update(item);
    }

    internal void Update(Clip item)
    {
        Item = item;
        string content = item.Text ?? $"Ảnh {item.Image!.Width} × {item.Image.Height}";
        if (item.Image is { Thumbnail: null }) content += " · Không mở được";
        if (content.Length > 500)
            content = content[..(char.IsHighSurrogate(content[499]) ? 499 : 500)];
        Hint = content;
        string preview = Regex.Replace(content, @"\s+", " ").Trim();
        if (preview.Length == 0) preview = "…";
        Title = item.Name.Length > 0 ? item.Name : preview;
        Detail = item.Name.Length > 0 ? preview : "";
        UpdateTime();
        OnPropertyChanged(string.Empty);
    }

    internal void UpdateTime()
    {
        var local = Item.Utc.ToLocalTime();
        Time = local.ToString(local.Date == DateTime.Today ? "HH':'mm" : "dd'/'MM");
        OnPropertyChanged(nameof(Time));
    }

    public override string ToString() => Label;
}

public sealed partial class ClipboardViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
    private readonly IClipboardMonitor _monitor;
    private readonly IClipboardStore _store;
    private readonly History _history = new();
    private readonly List<Capture> _waiting = [];
    private long _generation;
    private int _filter;
    private bool _started, _loaded, _dirty;
    private DateTime _retryAt = DateTime.MaxValue;
    private DateTime _dismiss = DateTime.MaxValue;
    private DateTime _midnight = DateTime.Today.AddDays(1).ToUniversalTime();
    private Clip? _editing;

    public ClipboardViewModel(WidgetInstance instance, IClipboardMonitor monitor, IClipboardStore store) : base(instance)
    {
        _monitor = monitor;
        _store = store;
    }

    public ObservableCollection<ClipRow> Pinned { get; } = [];
    public ObservableCollection<ClipRow> Recent { get; } = [];
    public bool Paused => Settings.GetBool(ClipboardDefinition.Paused);
    private bool Keep => Settings.GetBool(ClipboardDefinition.KeepHistory);
    private int Max => Settings.GetInt(ClipboardDefinition.MaxItems);
    public string PauseIcon => Paused ? "▶" : "⏸";
    public string PauseLabel => Paused ? "Tiếp tục" : "Tạm dừng";
    public bool CanUndo => _history.CanUndo;
    public bool HasPinned => Pinned.Count > 0;
    public bool HasRecent => Recent.Count > 0;
    public bool Empty => !HasRecent && !HasPinned;
    public bool HasHistory => _history.Recent.Count > 0;
    public bool EditText => _editing?.Image is null;
    public string FormTitle => _editing is null ? "Thêm mục ghim" : "Sửa mục ghim";
    public Task Initialization { get; private set; } = Task.CompletedTask;

    [ObservableProperty] private bool _ready;
    public bool ShowHint => Search.Length == 0;
    public bool HasSearch => Search.Length != 0;
    public bool ShowNameHint => PinName.Length == 0;
    public bool ShowBodyHint => Body.Length == 0 && EditText;
    public bool HasWarning => Warning.Length != 0;
    public bool HasFormError => FormError.Length != 0;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ShowHint)), NotifyPropertyChangedFor(nameof(HasSearch))] private string _search = "";
    [ObservableProperty] private string _emptyText = "Đang tải…";
    [ObservableProperty] private string _status = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasWarning))] private string _warning = "";
    [ObservableProperty] private int _page;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ShowNameHint))] private string _pinName = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ShowBodyHint))] private string _body = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasFormError))] private string _formError = "";

    public void Start()
    {
        if (_started || IsDisposed) return;
        _started = true;
        _monitor.Received += Receive;
        _monitor.Start(Paused, Settings.GetBool(ClipboardDefinition.SaveImages));
        Initialization = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        LoadedClips data;
        try { data = await _store.LoadAsync().ConfigureAwait(false); }
        catch
        {
            // Chưa đọc được thì không cho sửa: danh sách trống sẽ ghi đè mất mục ghim cũ. Thử lại ở OnTick.
            await _ui.InvokeAsync(() =>
            {
                if (IsDisposed) return;
                EmptyText = "Chưa đọc được dữ liệu Clipboard, đang thử lại…";
                _retryAt = DateTime.UtcNow.AddSeconds(15);
            });
            return;
        }
        await _ui.InvokeAsync(() =>
        {
            if (IsDisposed) return;
            _history.Load(data, Max, Keep);
            Ready = _loaded = true;
            if (data.Warning != null) Warn(data.Warning);
            bool changed = data.Recent.Length != _history.Recent.Count;
            foreach (var result in _waiting)
                if (result.Generation == _generation && !Paused && result.Item != null)
                    changed |= _history.Add(result.Item);
            _waiting.Clear();
            Refresh();
            if (changed || !Keep || data.Unsaved) Persist(!Keep);
        });
    }

    private void Receive(Capture capture) => _ui.InvokeAsync(() =>
    {
        if (IsDisposed) return;
        OnTick(DateTime.UtcNow);   // ở khay không có nhịp giây, hết hạn hoàn tác được dọn tại đây
        if (capture.Generation != _generation) return;
        if (capture.Error != null) { Warn(capture.Error); return; }
        if (Paused || capture.Item == null) return;
        if (!_loaded)
        {
            if (_waiting.Count >= Max) _waiting.RemoveAt(0);
            _waiting.Add(capture);
            return;
        }
        if (_history.Add(capture.Item)) Changed();
    });

    protected override void OnSettingChanged(string name)
    {
        switch (name)
        {
            case ClipboardDefinition.Paused:
                if (_started) _generation = _monitor.SetPaused(Paused);
                _waiting.Clear();
                OnPropertyChanged(nameof(Paused));
                OnPropertyChanged(nameof(PauseIcon));
                OnPropertyChanged(nameof(PauseLabel));
                break;
            case ClipboardDefinition.SaveImages:
                _monitor.SaveImages = Settings.GetBool(name);
                break;
            case ClipboardDefinition.MaxItems when _loaded:
                _history.Resize(Max);
                Changed();
                break;
            case ClipboardDefinition.KeepHistory when _loaded:
                Persist(true);
                break;
        }
    }

    private void Changed()
    {
        Refresh();
        Persist(false);
    }

    private int _revision;
    private async void Persist(bool immediately)
    {
        if (!_loaded || IsDisposed) return;
        _dirty = true;
        int revision = ++_revision;
        try
        {
            await _store.SaveAsync(_history.Snapshot(Keep), immediately).ConfigureAwait(false);
            _ = _ui.InvokeAsync(() => { if (!IsDisposed && revision == _revision) _dirty = false; });
        }
        catch
        {
            if (!_ui.HasShutdownStarted)
                _ = _ui.InvokeAsync(() => { if (!IsDisposed) Warn("Không lưu được clipboard."); });
        }
    }

    partial void OnSearchChanged(string value) => Refresh();

    private async void Refresh()
    {
        if (!_loaded || IsDisposed) return;
        int version = Interlocked.Increment(ref _filter);
        string query = Search;
        var pins = _history.Pinned.ToArray();
        var recent = _history.Recent.ToArray();
        if (!string.IsNullOrWhiteSpace(query))
        {
            Clip[] Filter(Clip[] list) => list.TakeWhile(_ => version == Volatile.Read(ref _filter))
                .Where(c => c.Matches(query)).ToArray();
            var result = await Task.Run(() => (Pins: Filter(pins), Recent: Filter(recent))).ConfigureAwait(false);
            _ = _ui.InvokeAsync(() => Apply(result.Pins, result.Recent, query, version));
        }
        else Apply(pins, recent, query, version);
    }

    private void Apply(Clip[] pins, Clip[] recent, string query, int version)
    {
        if (IsDisposed || version != _filter) return;
        Sync(Pinned, pins, true);
        Sync(Recent, recent, false);
        EmptyText = string.IsNullOrWhiteSpace(query)
            ? "Copy chữ hoặc ảnh, nội dung sẽ hiện ở đây." : "Không có kết quả.";
        OnPropertyChanged(nameof(HasPinned));
        OnPropertyChanged(nameof(HasRecent));
        OnPropertyChanged(nameof(HasHistory));
        OnPropertyChanged(nameof(Empty));
        OnPropertyChanged(nameof(CanUndo));
    }

    private void Sync(ObservableCollection<ClipRow> rows, Clip[] items, bool pinned)
    {
        var ids = items.Select(c => c.Id).ToHashSet();
        for (int i = rows.Count - 1; i >= 0; --i)
            if (!ids.Contains(rows[i].Item.Id)) rows.RemoveAt(i);
        for (int i = 0; i < items.Length; ++i)
        {
            int at = i;
            while (at < rows.Count && rows[at].Item.Id != items[i].Id) at++;
            if (at == rows.Count) rows.Insert(i, new(this, items[i], pinned));
            else
            {
                if (at != i) rows.Move(at, i);
                if (!ReferenceEquals(rows[i].Item, items[i])) rows[i].Update(items[i]);
            }
        }
    }

    [RelayCommand]
    private void TogglePause() => Settings.Set(ClipboardDefinition.Paused, !Paused);

    [RelayCommand]
    private void ClearSearch() => Search = "";

    [RelayCommand]
    private async Task CopyAsync(ClipRow row)
    {
        var item = row.Item;
        if (IsDisposed) return;
        try
        {
            byte[]? png = item.Image is null ? null : await _store.ReadAsync(item);
            if (IsDisposed) return;
            bool success = await _monitor.WriteAsync(item.Text, png);
            if (IsDisposed) return;
            if (!success) { Warn("Không copy được."); return; }
            var current = _history.Recent.FirstOrDefault(c => c.Id == item.Id);
            if (current != null && current.Same(item) && _history.Add(current with { Utc = DateTime.UtcNow }))
                Changed();
            Notify("Đã copy");
        }
        catch { if (!IsDisposed) Warn("Không mở được ảnh."); }
    }

    [RelayCommand]
    private void TogglePin(ClipRow row)
    {
        if (!_history.Toggle(row.Item, DateTime.UtcNow)) { Warn("Tối đa 100 mục ghim."); return; }
        Changed();
    }

    [RelayCommand]
    private void AddPin() => Edit(null);

    [RelayCommand]
    private void Edit(ClipRow? row)
    {
        if (!Ready || row is { Pinned: false }) return;
        _editing = row?.Item;
        PinName = _editing?.Name ?? "";
        Body = _editing?.Text ?? "";
        FormError = "";
        OnPropertyChanged(nameof(EditText));
        OnPropertyChanged(nameof(ShowBodyHint));
        OnPropertyChanged(nameof(FormTitle));
        Page = 1;
    }

    [RelayCommand]
    private void Cancel()
    {
        Page = 0;
        _editing = null;
        PinName = Body = FormError = "";
    }

    [RelayCommand]
    private void Save()
    {
        if (!Ready || Page != 1) return;
        FormError = _history.SavePin(_editing, PinName, Body, DateTime.UtcNow) ?? "";
        if (FormError.Length > 0) return;
        Cancel();
        Search = "";
        Changed();
    }

    [RelayCommand]
    private void Delete(ClipRow row)
    {
        _history.Delete(row.Item, DateTime.UtcNow);
        Notify("Đã xoá");
        Changed();
    }

    [RelayCommand]
    private void ClearHistory()
    {
        _history.Clear(DateTime.UtcNow);
        Notify("Đã xoá");
        Changed();
    }

    [RelayCommand]
    private void Undo()
    {
        if (_history.Undo(DateTime.UtcNow)) Notify(CanUndo ? "Đã xoá" : "");
        else Warn(CanUndo ? "Không thể khôi phục mục ghim." : "Đã hết hạn hoàn tác.");
        Changed();
    }

    private void Notify(string status)
    {
        Warning = "";
        Status = status;
        _dismiss = DateTime.UtcNow.AddSeconds(3);
    }

    private void Warn(string warning)
    {
        Status = "";
        Warning = warning;
        _dismiss = DateTime.UtcNow.AddSeconds(6);
    }

    public override void OnShown() => OnTick(DateTime.UtcNow);

    public override void OnTick(DateTime nowUtc)
    {
        if (IsDisposed) return;
        if (nowUtc >= _retryAt)
        {
            _retryAt = DateTime.MaxValue;
            Initialization = InitializeAsync();
        }
        if (_history.Expire(nowUtc))
        {
            OnPropertyChanged(nameof(CanUndo));
            if (!CanUndo && Status == "Đã xoá") Status = "";
            Persist(true);
        }
        if (nowUtc >= _dismiss)
        {
            Warning = "";
            Status = CanUndo ? "Đã xoá" : "";
            _dismiss = DateTime.MaxValue;
        }
        if (nowUtc >= _midnight)
        {
            _midnight = nowUtc.ToLocalTime().Date.AddDays(1).ToUniversalTime();
            foreach (var row in Pinned) row.UpdateTime();
            foreach (var row in Recent) row.UpdateTime();
        }
    }

    protected override void OnDispose()
    {
        Interlocked.Increment(ref _filter);
        _monitor.Received -= Receive;
        _waiting.Clear();
        Task? flush = null;
        try
        {
            if (_loaded && (_dirty || CanUndo)) flush = _store.SaveAsync(_history.Snapshot(Keep, true), true);
        }
        finally { _monitor.Stop(); }
        try { flush?.Wait(2000); } catch (AggregateException) { }
    }
}
