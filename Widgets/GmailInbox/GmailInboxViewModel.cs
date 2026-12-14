using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.GmailInbox;

public sealed partial class GmailInboxViewModel : WidgetViewModelBase
{
private readonly GmailInboxSettings _settings;
private readonly IGmailFeedSource? _feedSource;
private readonly IGmailAuthService? _authService;
private CancellationTokenSource? _cts;
private int _elapsedSeconds;
private bool _isActive;

    public GmailInboxViewModel(WidgetInstance instance, IGmailFeedSource? feedSource = null)
        : base(instance)
    {
        _feedSource = feedSource;
        _settings = GetSettings<GmailInboxSettings>();

        _watchedLabelOrFolder = string.IsNullOrWhiteSpace(_settings.WatchedLabelOrFolder)
            ? "INBOX"
            : _settings.WatchedLabelOrFolder.Trim();
        _ignoreSpam = _settings.IgnoreSpam;
        _notifyOnNewMail = _settings.NotifyOnNewMail;
        _maxItems = Math.Clamp(_settings.MaxItems, 3, 30);

        PopulateMessages(GetSampleItems(), raiseAlert: false);
    }

    public ObservableCollection<GmailMessageItem> Messages { get; } = [];

    public IReadOnlyList<string> MonitoredTargets { get; } =
    [
        "INBOX",
        "UNREAD",
        "IMPORTANT",
        "STARRED",
        "Work",
        "Personal"
    ];

    [ObservableProperty]
    private string _watchedLabelOrFolder = "INBOX";

    [ObservableProperty]
    private bool _ignoreSpam = true;

    [ObservableProperty]
    private bool _notifyOnNewMail = true;

    [ObservableProperty]
    private int _maxItems = 10;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _hasNewMailBanner;

    [ObservableProperty]
    private string _newMailSummary = string.Empty;

    [ObservableProperty]
    private string _statusText = "INBOX · 0 thư";

    public event Action<string, IReadOnlyList<GmailMessageItem>>? NewMailAlertRaised;

    partial void OnWatchedLabelOrFolderChanged(string value)
    {
        PersistSettings();
        _ = RefreshAsync();
    }

    partial void OnIgnoreSpamChanged(bool value)
    {
        PersistSettings();
        _ = RefreshAsync();
    }

    partial void OnNotifyOnNewMailChanged(bool value)
    {
        PersistSettings();
        if (!value)
        {
            ClearNewMailAlert();
        }
    }

    public override void OnShown()
    {
        _isActive = true;
        _elapsedSeconds = 0;
        _ = RefreshAsync();
    }

    public override void OnHidden()
    {
        _isActive = false;
        _cts?.Cancel();
    }

    public override void OnTick(DateTime nowUtc)
    {
        if (!_isActive || IsBusy) return;

        int interval = Math.Max(15, _settings.PollIntervalSeconds);
        _elapsedSeconds++;
        if (_elapsedSeconds >= interval)
        {
            _elapsedSeconds = 0;
            _ = RefreshAsync();
        }
    }

    [RelayCommand]
    public async Task RefreshAsync()
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        try
        {
            IsBusy = true;
            _elapsedSeconds = 0;

            string label = string.IsNullOrWhiteSpace(WatchedLabelOrFolder)
                ? "INBOX"
                : WatchedLabelOrFolder.Trim();

            IReadOnlyList<GmailMessageItem> sourceItems = _feedSource is not null
                ? await _feedSource.FetchAsync(label, IgnoreSpam, MaxItems, ct)
                : GetSampleItems();

            if (ct.IsCancellationRequested) return;

            var filtered = sourceItems
                .Where(m => !IgnoreSpam || !m.IsSpam)
                .Where(m => MatchesLabel(m, label))
                .OrderByDescending(m => m.ReceivedAtLocal)
                .Take(MaxItems)
                .ToList();

            PopulateMessages(filtered, raiseAlert: true);
        }
        catch (OperationCanceledException)
        {
            // Bỏ qua khi bị hủy
        }
        catch (Exception ex)
        {
            StatusText = $"Lỗi: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void DismissAlert()
    {
        ClearNewMailAlert();
    }

    [RelayCommand]
    private void MarkAsRead(GmailMessageItem? item)
    {
        if (item is null) return;
        item.IsUnread = false;
        item.IsNewArrival = false;

        if (!Messages.Any(m => m.IsNewArrival))
        {
            ClearNewMailAlert();
        }

        UpdateStatusText();
    }

    private void PopulateMessages(List<GmailMessageItem> items, bool raiseAlert)
    {
        string label = string.IsNullOrWhiteSpace(WatchedLabelOrFolder)
            ? "INBOX"
            : WatchedLabelOrFolder.Trim();

        if (items.Count > 0)
        {
            string newestId = items[0].Id;

            if (raiseAlert &&
                !string.IsNullOrWhiteSpace(_settings.LastSeenMessageId) &&
                _settings.LastSeenMessageId != newestId)
            {
                var arrived = new List<GmailMessageItem>();
                foreach (var msg in items)
                {
                    if (msg.Id == _settings.LastSeenMessageId) break;
                    msg.IsNewArrival = true;
                    arrived.Add(msg);
                }

                if (arrived.Count > 0 && NotifyOnNewMail)
                {
                    HasNewMailBanner = true;
                    NewMailSummary = arrived.Count == 1
                        ? $"Mail mới ({label}): {arrived[0].Subject}"
                        : $"{arrived.Count} mail mới trong {label}";
                    NewMailAlertRaised?.Invoke(NewMailSummary, arrived);
                }
            }

            _settings.LastSeenMessageId = newestId;
            SaveSettings(_settings);
        }

        Messages.Clear();
        foreach (var item in items)
        {
            Messages.Add(item);
        }

        UpdateStatusText();
    }

    private void ClearNewMailAlert()
    {
        HasNewMailBanner = false;
        NewMailSummary = string.Empty;
        foreach (var item in Messages)
        {
            item.IsNewArrival = false;
        }
    }

    private void UpdateStatusText()
    {
        int unread = Messages.Count(m => m.IsUnread);
        StatusText = $"{WatchedLabelOrFolder} · {Messages.Count} thư ({unread} chưa đọc)";
    }

    private static bool MatchesLabel(GmailMessageItem item, string target)
    {
        if (string.Equals(target, "ALL", StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(target, "UNREAD", StringComparison.OrdinalIgnoreCase))
            return item.IsUnread;

        return string.Equals(item.LabelOrFolder, target, StringComparison.OrdinalIgnoreCase);
    }

    private void PersistSettings()
    {
        _settings.WatchedLabelOrFolder = string.IsNullOrWhiteSpace(WatchedLabelOrFolder)
            ? "INBOX"
            : WatchedLabelOrFolder.Trim();
        _settings.IgnoreSpam = IgnoreSpam;
        _settings.NotifyOnNewMail = NotifyOnNewMail;
        _settings.MaxItems = MaxItems;
        SaveSettings(_settings);
    }

    private static List<GmailMessageItem> GetSampleItems()
    {
        var now = DateTime.Now;
        return
        [
            new()
            {
                Id = "gm-001",
                Sender = "Google Cloud",
                Subject = "Báo cáo sử dụng hằng tuần",
                Snippet = "Không có cảnh báo bất thường nào được ghi nhận.",
                ReceivedAtLocal = now.AddMinutes(-5),
                LabelOrFolder = "INBOX",
                IsUnread = true,
                IsSpam = false
            },
            new()
            {
                Id = "gm-002",
                Sender = "Nguyễn An",
                Subject = "Tài liệu thiết kế giao diện",
                Snippet = "Mình đã cập nhật bản nháp cho màn hình phụ...",
                ReceivedAtLocal = now.AddMinutes(-42),
                LabelOrFolder = "Work",
                IsUnread = true,
                IsSpam = false
            },
            new()
            {
                Id = "gm-003",
                Sender = "Newsletter",
                Subject = "Bản tin công nghệ tháng 12",
                Snippet = "Tổng hợp các thay đổi nổi bật trong năm...",
                ReceivedAtLocal = now.AddHours(-2),
                LabelOrFolder = "IMPORTANT",
                IsUnread = false,
                IsSpam = false
            },
            new()
            {
                Id = "gm-900",
                Sender = "Lottery Bot",
                Subject = "Chúc mừng bạn trúng thưởng",
                Snippet = "Bấm vào đây để nhận quà...",
                ReceivedAtLocal = now.AddMinutes(-15),
                LabelOrFolder = "SPAM",
                IsUnread = true,
                IsSpam = true
            }
        ];
    }

    public override void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        base.Dispose();
    }




[ObservableProperty]
private bool _isSignedIn;

[ObservableProperty]
private string _connectedEmail = "Chưa đăng nhập";

[RelayCommand]
private async Task SignInAsync()
{
    if (_authService is null)
    {
        StatusText = "Chưa cấu hình IGmailAuthService (đang chạy dữ liệu mẫu)";
        return;
    }

    try
    {
        IsBusy = true;
        bool ok = await _authService.SignInAsync();
        if (ok)
        {
            IsSignedIn = true;
            ConnectedEmail = _authService.ConnectedEmail ?? "Đã kết nối Gmail";
            await RefreshAsync();
        }
    }
    catch (Exception ex)
    {
        StatusText = $"Đăng nhập thất bại: {ex.Message}";
    }
    finally
    {
        IsBusy = false;
    }
}

[RelayCommand]
private async Task SignOutAsync()
{
    if (_authService is null) return;

    await _authService.SignOutAsync();
    IsSignedIn = false;
    ConnectedEmail = "Chưa đăng nhập";
    Messages.Clear();
    StatusText = "Đã đăng xuất";
}


}