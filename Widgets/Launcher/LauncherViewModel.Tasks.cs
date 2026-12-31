using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MiniDashboard.Widgets.Launcher;

public sealed partial class LauncherViewModel
{
    private async Task ApplyAsync(CancellationToken token, Action apply)
    {
        if (token.IsCancellationRequested || _dispatcher?.HasShutdownStarted == true) return;
        void Update()
        {
            if (!IsDisposed && !token.IsCancellationRequested) apply();
        }
        if (_dispatcher is null || _dispatcher.CheckAccess()) Update();
        else
        {
            try { await _dispatcher.InvokeAsync(Update); }
            catch (OperationCanceledException) { }
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenAsync(LauncherItem item) => RunAsync([item], false);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task LocateAsync(LauncherItem item) => RunAsync([item], true);

    private readonly HashSet<Guid> _startingGroups = [];

    private bool CanOpenGroup(LauncherGroup? group) =>
        !IsDisposed && group != null && !_startingGroups.Contains(group.Id);

    [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(CanOpenGroup))]
    public async Task OpenGroupAsync(LauncherGroup group)
    {
        var id = group.Id;
        if (IsDisposed || !_startingGroups.Add(id)) return;
        try
        {
            OpenGroupCommand.NotifyCanExecuteChanged();
            await RunAsync([.. group.Items], false);
        }
        finally
        {
            _startingGroups.Remove(id);
            if (!IsDisposed) OpenGroupCommand.NotifyCanExecuteChanged();
        }
    }

    private async Task RunAsync(LauncherItem[] items, bool locate)
    {
        if (IsDisposed) return;
        var token = _lifetime.Token;
        List<string> failures = [];
        Notify("");
        foreach (var item in items)
        {
            if (token.IsCancellationRequested) return;
            LauncherStart start;
            try { start = await _runner.RunAsync(item, locate, token).ConfigureAwait(false); }
            catch (Exception ex) { start = new LauncherStart(LauncherRunner.Describe(ex)); }
            if (start.Error is not null) failures.Add($"{item.Name}: {start.Error}");
            if (start.Completion is { } completion) _ = ObserveAsync(item.Name, completion, token);
        }
        if (failures.Count > 0) await ApplyAsync(token, () => AppendError(string.Join(" · ", failures)));
    }

    private async Task ObserveAsync(string name, Task<string?> completion, CancellationToken token)
    {
        string? reason;
        try { reason = await completion.WaitAsync(token).ConfigureAwait(false); }
        catch (Exception ex) { reason = LauncherRunner.Describe(ex); }
        if (reason != null) await ApplyAsync(token, () => AppendError($"{name}: {reason}"));
    }

    private void AppendError(string error) =>
        Notify(string.IsNullOrEmpty(_notice) ? error : $"{_notice} · {error}");

    public async Task ImportAsync(LauncherDrop? drop, LauncherGroup target)
    {
        if (IsDisposed || !CanEdit || !Groups.Contains(target)) return;
        var token = _lifetime.Token;
        IReadOnlyList<LauncherItem> items;
        try
        {
            items = drop is null ? [] :
                await LauncherDropParser.ParseAsync(drop, _shell, token).ConfigureAwait(false);
        }
        catch (Exception) { items = []; }

        await ApplyAsync(token, () =>
        {
            if (items.Count == 0)
            {
                Notify("Không đọc được file hoặc link.");
                return;
            }
            var group = Groups.Contains(target) ? target : Groups[0];
            int added = 0;
            foreach (var item in items)
            {
                if (group.Items.Any(item.SameAction)) continue;
                group.Items.Add(item);
                added++;
            }
            string notice = added < items.Count ? "Đã bỏ qua nút trùng trong nhóm." : "";
            if (drop is not null && items.Count < drop.Paths.Length)
                notice = ("Có file không đọc được. " + notice).TrimEnd();
            if (added > 0) Changed(notice);
            else Notify(notice);
        });
    }

    private double _dpi = 1;
    private int Pixels => (int)Math.Ceiling(IconSize * _dpi);
    private readonly Dictionary<(string Path, int Pixels), Task<BitmapSource?>> _icons = [];

    public void SetDpi(double scale, bool retryFailed = false)
    {
        if (IsDisposed || scale == _dpi && !retryFailed) return;
        if (retryFailed)
            foreach (var key in _icons.Where(p => p.Value.IsCompletedSuccessfully && p.Value.Result is null)
                                      .Select(p => p.Key).ToArray())
                _icons.Remove(key);
        _dpi = scale;
        RefreshIcons();
    }

    private void RefreshIcons()
    {
        if (IsDisposed) return;
        int pixels = Pixels;
        var used = new HashSet<(string, int)>();
        foreach (var item in Groups.SelectMany(group => group.Items))
        {
            if (item.Symbol.Length > 0 || item.Kind is LauncherKind.Link or LauncherKind.Command) continue;
            string path = item.Kind == LauncherKind.App ? @"shell:AppsFolder\" + item.Target : item.Target;
            var key = (path, pixels);
            used.Add(key);
            if (_visible == null) continue;
            var token = _visible.Token;
            if (!_icons.TryGetValue(key, out var job) || job.IsCanceled || job.IsFaulted)
                _icons[key] = job = FetchIconAsync(path, pixels, token);
            _ = AssignIconAsync(item, pixels, job, token);
        }
        foreach (var key in _icons.Keys.Except(used).ToArray()) _icons.Remove(key);
    }

    private async Task<BitmapSource?> FetchIconAsync(string path, int pixels, CancellationToken token)
    {
        try { return await _shell.IconAsync(path, pixels, token).ConfigureAwait(false); }
        catch (Exception) when (!token.IsCancellationRequested) { return null; }
    }

    private async Task AssignIconAsync(LauncherItem item, int pixels, Task<BitmapSource?> job, CancellationToken token)
    {
        BitmapSource? icon;
        try { icon = await job.ConfigureAwait(false); }
        catch (Exception) { return; }
        await ApplyAsync(token, () =>
        {
            if (Pixels == pixels) item.Icon = icon;
        });
    }

    private IReadOnlyList<InstalledApp>? _apps;
    private int _appRequest;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(FilteredApps), nameof(AppStatus))]
    private string _search = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(AppStatus))]
    private bool _appsLoading;
    [ObservableProperty] private bool _appRefreshFailed;

    public IEnumerable<InstalledApp> FilteredApps => (_apps ?? []).Where(a =>
        a.Name.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase));
    public string AppStatus => AppsLoading ? (_apps == null ? "↻ Đang tải ứng dụng…" : "") : _apps is null
        ? "Không đọc được danh sách ứng dụng." : !FilteredApps.Any() ? "Không tìm thấy ứng dụng." : "";

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ChooseAppAsync()
    {
        if (IsDisposed) return;
        Search = "";
        PageIndex = 2;
        await LoadAppsAsync();
    }

    private async Task LoadAppsAsync()
    {
        if (_visible is null) return;
        var token = _visible.Token;
        int request = ++_appRequest;
        AppRefreshFailed = false;
        AppsLoading = true;
        IReadOnlyList<InstalledApp>? list;
        try { list = await _shell.AppsAsync(token).ConfigureAwait(false); }
        catch (Exception) { list = null; }
        await ApplyAsync(token, () =>
        {
            if (request != _appRequest) return;
            if (list != null) _apps = list;
            AppRefreshFailed = list == null && _apps != null;
            AppsLoading = false;
            OnPropertyChanged(nameof(FilteredApps));
        });
    }

    [RelayCommand]
    private void SelectApp(InstalledApp app)
    {
        Editor.SelectApp(app);
        PageIndex = 1;
    }

    [RelayCommand] private void BackToEditor() => PageIndex = 1;
}
