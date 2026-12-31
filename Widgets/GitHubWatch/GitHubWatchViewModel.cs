using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Models;
using MiniDashboard.Services;

namespace MiniDashboard.Widgets.GitHubWatch;

public sealed partial class GitHubWatchViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private readonly IGitHubWatchStore _store;
    private readonly IGitCredentialSource _source;
    private readonly GitHubClient _client;
    private readonly INotificationService _notifications;
    private readonly TimeProvider _clock;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;
    private readonly Action<string> _open;
    private WatchState _state = new();
    private GitCredential? _credential, _expired;
    private bool _started, _shown, _silent, _login, _list, _refresh;
    private DateTimeOffset? _updated, _retry, _limited, _settle;
    private Catalog _catalog = new([], false);
    private IReadOnlyList<Repository> _rows = [];
    private List<RepoChoice> _choices = [];
    private long _minute = -1;

    public GitHubWatchViewModel(WidgetInstance instance, IGitHubWatchStore store, IGitCredentialSource source,
        GitHubClient client, INotificationService notifications, TimeProvider? clock = null,
        Func<TimeSpan, CancellationToken, Task>? delay = null, Action<string>? open = null) : base(instance)
    {
        _store = store;
        _source = source;
        _client = client;
        _notifications = notifications;
        _clock = clock ?? TimeProvider.System;
        _delay = delay ?? ((span, ct) => Task.Delay(span, _clock, ct));
        _open = open ?? (url => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }));
    }

    [ObservableProperty] private int _pageIndex;
    [ObservableProperty] private string _search = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HeaderText))] private string _updatedText = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasHint))] private string _catalogHint = "";
    [ObservableProperty] private string _countText = "";
    [ObservableProperty] private IReadOnlyList<RepoChoice> _choicesShown = [];
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasProjects)),
     NotifyPropertyChangedFor(nameof(ShowProgress)), NotifyPropertyChangedFor(nameof(HeaderText))]
    private IReadOnlyList<RepoRow> _projects = [];
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasPulls))]
    private IReadOnlyList<PullRow> _ready = [];
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasError))]
    private string _error = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsLoading)),
     NotifyPropertyChangedFor(nameof(ShowProgress)), NotifyPropertyChangedFor(nameof(HeaderText))]
    private string _progress = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ShowLogin)), NotifyPropertyChangedFor(nameof(ShowChoose))]
    private bool _connected;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ShowLogin))]
    private bool _signingIn;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ShowLogin))]
    private bool _storageReady;

    public bool HasPulls => Ready.Count > 0;
    public bool HasHint => CatalogHint.Length > 0;
    public bool HasProjects => Projects.Count > 0;
    public bool IsLoading => Progress.Length > 0;

    // Đã có dữ liệu thì báo đang tải ở đầu trang, để danh sách không nhảy mỗi chu kỳ.
    public bool ShowProgress => IsLoading && !HasProjects;
    public string HeaderText => IsLoading && HasProjects ? Progress : UpdatedText;
    public bool HasError => Error.Length > 0;
    public bool ShowLogin => StorageReady && !Connected && !SigningIn;
    public bool ShowChoose => Connected && _state.Repositories.Length == 0;

    private DateTimeOffset Now => _clock.GetUtcNow();
    private bool Active => !IsDisposed && StorageReady && (_shown || Settings.GetBool(GitHubWatchDefinition.Background));
    private TimeSpan Period => TimeSpan.FromMinutes(Math.Max(_shown ? 1 : 5, Settings.GetInt(GitHubWatchDefinition.RefreshMinutes)));

    public void StartWatching()
    {
        if (IsDisposed || _started) return;
        try
        {
            _state = _store.Load();
            _silent = _state.Username != null;
            _started = StorageReady = true;
            Error = "";
        }
        catch (NewerWatchVersionException ex) { Error = ex.Message; }
        catch (Exception) { Error = "Không đọc được dữ liệu đã lưu. Bấm ↻ để thử lại."; }
        Wake();
    }

    public override void OnShown()
    {
        if (IsDisposed) return;
        _shown = true;
        UpdateTimes(Now);
        if (!_started) StartWatching();
        else Wake();
    }

    public override void OnHidden()
    {
        _shown = false;
        _login = false;
        Wake();
    }

    protected override void OnSettingChanged(string name) => Wake();

    public override void OnTick(DateTime nowUtc)
    {
        if (!_shown || IsDisposed) return;
        var now = new DateTimeOffset(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc));
        UpdateTimes(now);
        if (!_running && Next(now).Work != Work.None) Wake();
    }

    protected override void OnDispose()
    {
        _shown = false;
        _credential = _expired = null;
        _operation?.Cancel();
    }

    [RelayCommand]
    private void SignIn()
    {
        if (!ShowLogin || !_shown || IsDisposed) return;
        _login = true;
        _silent = false;
        _retry = null;
        Wake();
    }

    [RelayCommand]
    private void Cancel()
    {
        if (!SigningIn) return;
        _silent = _login = false;
        _operation?.Cancel();
    }

    [RelayCommand]
    private void Refresh()
    {
        if (IsDisposed || !_shown) return;
        if (!_started) { StartWatching(); return; }
        _retry = null;
        if (Connected)
        {
            if (PageIndex == 1) _list = true;
            else if (_work != Work.Feed) _refresh = true;
        }
        Wake();
    }

    [RelayCommand]
    private void Choose()
    {
        if (!Connected || IsDisposed) return;
        PageIndex = 1;
        Search = "";
        RebuildChoices();
        _list = true;
        Wake();
    }

    [RelayCommand]
    private void Done()
    {
        PageIndex = 0;
        _list = false;
        _catalogRetry = _settle = null;
        if (_work == Work.Catalog) _operation?.Cancel();
        Wake();
    }

    [RelayCommand]
    private void Disconnect()
    {
        if (IsDisposed || !Connected) return;
        _silent = _login = _refresh = _list = false;
        _credential = _expired = null;
        Connected = false;
        _operation?.Cancel();
        PageIndex = 0;
        _retry = null;
        ForgetData();
        Error = "";
        var disconnected = _state with { Username = null };
        if (!Save(disconnected))
        {
            _state = disconnected;
            Error = "Đã ngắt kết nối trong phiên này. Không lưu được thay đổi.";
        }
        Wake();
    }

    private void ForgetData()
    {
        _updated = _deniedAt = _catalogRetry = _settle = null;
        _catalog = new([], false);
        _choices.Clear();
        ChoicesShown = [];
        _rows = [];
        DisplayRows();
    }

    private bool Save(WatchState next)
    {
        if (ReferenceEquals(_state, next)) return true;
        try
        {
            _store.Save(next);
            _state = next;
            return true;
        }
        catch (Exception)
        {
            Error = "Không lưu được dữ liệu GitHub.";
            return false;
        }
    }

    private void Toggle(string name)
    {
        if (!Connected || IsDisposed || !GitHubLinks.IsRepository(name)) return;
        var names = _state.Repositories.ToList();
        var marks = new Dictionary<string, RepoMark>(_state.Marks);
        int index = names.FindIndex(n => name.Equals(n, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
        {
            marks.Remove(names[index]);
            names.RemoveAt(index);
        }
        else if (names.Count < 30) names.Add(name);
        else return;

        if (!Save(_state with { Repositories = names.ToArray(), Marks = marks })) return;
        _refresh = true;
        _retry = null;
        _settle = Now.AddSeconds(1.5);   // chọn nhiều dự án liền nhau chỉ tải một lần
        if (_work == Work.Feed) _operation?.Cancel();
        _rows = _rows.Where(r => names.Contains(r.Key)).ToArray();
        DisplayRows();
        UpdateSelection();
        Wake();
    }

    private void RebuildChoices()
    {
        _choices = _catalog.Names.Concat(_state.Repositories).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(name => new RepoChoice(name, Toggle)).ToList();
        UpdateSelection();
        Filter();
    }

    private void UpdateSelection()
    {
        var selected = _state.Repositories.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var item in _choices)
        {
            item.Selected = selected.Contains(item.Name);
            item.Available = item.Selected || selected.Count < 30;
        }
        CountText = $"{selected.Count}/30";
        OnPropertyChanged(nameof(ShowChoose));
    }

    partial void OnSearchChanged(string value) => Filter();

    private void Filter()
    {
        var term = Search.Trim();
        ChoicesShown = _choices.Where(c => c.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
        CatalogHint = _catalog.Truncated ? "Chỉ xét 300 dự án gần nhất."
            : ChoicesShown.Count == 0 ? "Không có dự án phù hợp." : "";
    }

    private void DisplayRows()
    {
        Projects = _rows.Select(r => new RepoRow(r, Open))
            .OrderByDescending(r => r.Failed || r.HasError || r.HasFailedPulls).ToArray();
        Ready = _rows.Where(r => r.Error == null)
            .SelectMany(r => r.Pulls.Where(p => GitHubWatchRules.Ready(r.Permission, p))
                .Select(p => (r.Name, Pull: p)))
            .OrderByDescending(x => x.Pull.UpdatedAt)
            .Select(x => new PullRow(x.Name, x.Pull, Open)).ToArray();
        UpdatedText = _updated?.ToLocalTime().ToString("HH:mm") ?? "";
        _minute = -1;
        UpdateTimes(Now);
    }

    private void UpdateTimes(DateTimeOffset now)
    {
        long minute = now.ToUnixTimeSeconds() / 60;
        if (_minute == minute) return;
        _minute = minute;
        foreach (var row in Projects) row.UpdateAge(now);
        foreach (var row in Ready) row.UpdateAge(now);
    }

    private void Open(string url)
    {
        if (!IsDisposed && Connected && GitHubLinks.IsGitHub(url))
        {
            try { _open(url); }
            catch (Exception) { Error = "Không mở được trình duyệt."; }
        }
    }
}
