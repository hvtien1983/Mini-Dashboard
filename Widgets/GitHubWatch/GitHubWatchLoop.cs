namespace MiniDashboard.Widgets.GitHubWatch;

public sealed partial class GitHubWatchViewModel
{
    // Các điểm vào và continuation ở đây cùng chạy trên Dispatcher của host WPF.
    // Chỉ vòng này được bắt đầu I/O. Huỷ không nhả chỗ trước khi tác vụ cũ kết thúc.
    private enum Work { None, Wait, Silent, Login, Catalog, Feed }
    private bool _running;
    private Work _work;
    private CancellationTokenSource? _operation;
    private DateTimeOffset? _failedAt;
    private DateTimeOffset? _deniedAt;
    private DateTimeOffset? _catalogRetry;

    private (Work Work, DateTimeOffset? Due) Next(DateTimeOffset now)
    {
        if (!Active) return (Work.None, null);
        if (_login && _shown) return (Work.Login, null);
        if (!_silent && !Connected) return (Work.None, null);
        bool list = _shown && PageIndex == 1 && (_list || now >= _catalogRetry);
        if (!_silent && !list && _state.Repositories.Length == 0) return (Work.None, null);

        var retry = _retry;
        if (_limited is { } limit && (retry == null || limit > retry)) retry = limit;
        if (!_shown && retry != null && _failedAt is { } failed && retry < failed.AddMinutes(5))
            retry = failed.AddMinutes(5);
        if (retry > now) return (Work.None, retry);
        if (_silent) return (Work.Silent, null);
        if (list) return (Work.Catalog, null);
        if (_settle > now) return (Work.None, _settle);
        if (!_refresh && _deniedAt is { } denied && now < denied + Period)
            return (Work.None, denied + Period);
        if (_refresh || _updated == null || retry != null || now >= _updated + Period)
            return (Work.Feed, null);
        return (Work.None, _updated + Period);
    }

    private void Wake()
    {
        if (IsDisposed) return;
        if (!Active) _login = false;
        if (!Active || _work == Work.Wait)
            _operation?.Cancel();
        if (!_running && Active) _ = RunAsync();
    }

    private async Task RunAsync()
    {
        _running = true;
        try
        {
            while (Active)
            {
                var now = Now;
                var (work, due) = Next(now);
                if (work == Work.None)
                {
                    // Khi hiện, OnTick sẽ đánh thức đúng hạn. Khi ẩn chỉ đặt một lần chờ.
                    if (_shown || due == null) break;
                    work = Work.Wait;
                }
                using var source = new CancellationTokenSource();
                _operation = source;
                _work = work;
                try
                {
                    if (work == Work.Wait)
                    {
                        var pause = due!.Value - now;
                        if (pause > TimeSpan.FromDays(1)) pause = TimeSpan.FromDays(1);
                        try { await _delay(pause, source.Token); }
                        catch (Exception) when (!source.IsCancellationRequested)
                        {
                            // Nếu bộ chờ được tiêm lỗi, không để vòng nền lặp nóng hoặc dừng hẳn.
                            await Task.Delay(pause, source.Token);
                        }
                    }
                    else
                    {
                        if (_limited <= now) _limited = null;
                        _retry = null;
                        // Lỗi tải giữ nguyên tới khi tải được, để dòng lỗi không chớp mỗi lần thử lại.
                        if (work != Work.Feed) Error = "";
                        await ExecuteAsync(work, source.Token);
                    }
                }
                catch (Exception ex)
                {
                    if (!source.IsCancellationRequested) HandleError(work, ex);
                }
                finally
                {
                    _work = Work.None;
                    _operation = null;
                    if (!IsDisposed)
                    {
                        SigningIn = false;
                        Progress = "";
                    }
                }
            }
        }
        finally { _running = false; }
    }

    private async Task ExecuteAsync(Work work, CancellationToken ct)
    {
        if (work is Work.Login or Work.Silent)
        {
            bool interactive = work == Work.Login;
            _login = false;
            SigningIn = true;
            Progress = interactive ? "↻ Đang đăng nhập…" : "↻ Đang kiểm tra đăng nhập…";
            if (interactive && _expired != null)
            {
                await _source.RejectAsync(_expired, ct);
                ct.ThrowIfCancellationRequested();
                _expired = null;
            }
            var user = await _source.FillAsync(interactive ? null : _state.Username, ct);
            ct.ThrowIfCancellationRequested();
            _silent = false;
            // Dữ liệu tài khoản cũ có thể là riêng tư, không hiện lại cho tài khoản khác.
            if (!user.Username.Equals(_state.Username, StringComparison.OrdinalIgnoreCase)) ForgetData();
            if (_state.Username != user.Username && !Save(_state with { Username = user.Username })) return;
            _credential = user;
            Connected = true;
            _refresh = true;
            if (_limited > Now) ShowLimit();
            return;
        }

        if (work == Work.Catalog)
        {
            _list = true;
            _catalogRetry = null;
            Progress = "↻ Đang tải dự án…";
            var catalog = await _client.ListAsync(_credential!, ct);
            ct.ThrowIfCancellationRequested();
            _catalog = catalog;
            _list = false;
            RebuildChoices();
            return;
        }

        Progress = "↻ Đang cập nhật…";
        var rows = await _client.ReadAsync(_credential!, _state.Repositories, ct);
        ct.ThrowIfCancellationRequested();
        var update = GitHubWatchRules.Evaluate(_state, rows, Settings.GetBool(GitHubWatchDefinition.NotifyPr),
            Settings.GetBool(GitHubWatchDefinition.NotifyBuild));
        Error = "";
        _rows = rows;
        _updated = Now;
        _deniedAt = null;
        _refresh = false;
        DisplayRows();

        // Một lần ghi cho toàn bộ các lô, trước khi phát bóng. Ghi lỗi thì giữ mốc cũ để thử lại.
        if (!Save(update.State))
        {
            BackOff();
            return;
        }
        if (update.Notices.Count == 0 || ct.IsCancellationRequested) return;
        var top = update.Notices[0];
        var title = update.Notices.Count > 1 ? $"GitHub · {update.Notices.Count} thông báo"
            : top.IsFailure ? "GitHub · Build lỗi" : "GitHub · PR mới";
        try
        {
            var message = top.Message.Length > 240 ? top.Message[..239] + "…" : top.Message;
            _notifications.Show(title, message, () => Open(top.Url));
        }
        catch (Exception) { Error = "Không hiện được thông báo GitHub."; }
    }

    private void HandleError(Work work, Exception error)
    {
        switch (error)
        {
            case GitHubExpiredException:
                _expired = _credential;
                _credential = null;
                _silent = _list = false;
                Connected = false;
                PageIndex = 0;
                Error = "Đăng nhập GitHub đã hết hạn";
                break;
            case CredentialException:
                _silent = false;
                Error = error.Message;
                break;
            case GitHubLimitException limited:
                _failedAt = Now;
                _limited = limited.RetryAt > Now ? limited.RetryAt : Now.AddMinutes(1);
                ShowLimit();
                break;
            case GitHubPermissionException:
                Error = "Không đủ quyền truy cập GitHub.";
                if (work == Work.Catalog) _list = false;
                else
                {
                    _refresh = false;
                    _deniedAt = Now;
                }
                break;
            default:
                Error = error switch
                {
                    TimeoutException => "Quá thời gian chờ Git.",
                    _ when work is Work.Login or Work.Silent => "Không đăng nhập được GitHub.",
                    _ => "Không tải được GitHub. Kiểm tra kết nối."
                };
                if (work == Work.Silent && error is not (TimeoutException or OperationCanceledException))
                    _silent = false;
                if (work == Work.Catalog)
                {
                    _list = false;
                    _catalogRetry = Now.AddMinutes(1);
                    return;
                }
                BackOff();
                break;
        }
    }

    private void BackOff()
    {
        _failedAt = Now;
        _retry = _failedAt.Value.AddMinutes(1);
    }

    private void ShowLimit() => Error = $"GitHub giới hạn lượt gọi. Thử lại lúc {_limited?.ToLocalTime():HH:mm:ss}.";
}
