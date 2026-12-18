using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Core;
using MiniDashboard.Models;
using MiniDashboard.Controls;

namespace MiniDashboard.Widgets.GmailInbox;

public sealed partial class GmailInboxViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private readonly GmailInboxSettings _settings;
    private readonly IGmailFeedSource? _feedSource;
    private readonly IGmailAuthService? _authService;
    private CancellationTokenSource? _cts;
    private int _elapsedSeconds;
    private bool _isActive;
    private bool _isUpdatingLabels;

    public GmailInboxViewModel(
        WidgetInstance instance,
        IGmailFeedSource? feedSource = null,
        IGmailAuthService? authService = null)
        : base(instance)
    {
        _feedSource = feedSource;
        _authService = authService;
        _settings = GetSettings<GmailInboxSettings>();

        _watchedLabelOrFolder = string.IsNullOrWhiteSpace(_settings.WatchedLabelOrFolder)
            ? "INBOX"
            : _settings.WatchedLabelOrFolder.Trim();
        _ignoreSpam = _settings.IgnoreSpam;
        _notifyOnNewMail = _settings.NotifyOnNewMail;
        _maxItems = Math.Clamp(_settings.MaxItems, 3, 30);

        _isSignedIn = _authService?.IsSignedIn ?? false;
        _connectedEmail = _isSignedIn && !string.IsNullOrWhiteSpace(_authService?.ConnectedEmail)
            ? _authService!.ConnectedEmail!
            : "Chưa đăng nhập";

        if (_feedSource is null)
        {
            PopulateMessages(GetSampleItems(), raiseAlert: false);
        }
        else if (!_isSignedIn)
        {
            StatusText = "Vui lòng đăng nhập Google để tải mail";
        }

        // Đặt ở cuối constructor để mọi field đã được gán xong
        _ = AutoSignInAsync();
    }

    public ObservableCollection<GmailMessageItem> Messages { get; } = [];

    [ObservableProperty]
    private IReadOnlyList<string> _monitoredTargets = ["INBOX"];

    /// <summary>Chỉ true khi đọc được nhãn thật từ Gmail; false thì ẩn dòng Mục/Nhãn.</summary>
    [ObservableProperty]
    private bool _hasLabelChoices;

    [ObservableProperty]
    private bool _isSignedIn;

    [ObservableProperty]
    private string _connectedEmail = "Chưa đăng nhập";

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

    [ObservableProperty]
    private bool _isAutoSigningIn = true;

    public event Action<string, IReadOnlyList<GmailMessageItem>>? NewMailAlertRaised;

    partial void OnWatchedLabelOrFolderChanged(string value)
    {
        // Đang thay danh sách nhãn: ComboBox có thể đẩy tạm giá trị null về đây, bỏ qua
        if (_isUpdatingLabels || string.IsNullOrWhiteSpace(value))
            return;

        PersistSettings();
        if (_feedSource is null || IsSignedIn)
            _ = RefreshAsync();
    }

    partial void OnIgnoreSpamChanged(bool value)
    {
        PersistSettings();
        if (_feedSource is null || IsSignedIn)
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
        if (IsDisposed) return;
        _isActive = true;
        _elapsedSeconds = 0;

        if (_authService is not null)
        {
            IsSignedIn = _authService.IsSignedIn;
            if (IsSignedIn && !string.IsNullOrWhiteSpace(_authService.ConnectedEmail))
                ConnectedEmail = _authService.ConnectedEmail!;
        }

        if (_feedSource is null || IsSignedIn)
        {
            _ = RefreshAsync();
        }
        else if (!IsAutoSigningIn)
        {
            StatusText = "Vui lòng đăng nhập Google để tải mail";
        }
    }

    public override void OnHidden()
    {
        if (IsDisposed) return;
        _isActive = false;
        _cts?.Cancel();
    }

    public override void OnTick(DateTime nowUtc)
    {
        if (IsDisposed || !_isActive || IsBusy) return;
        if (_feedSource is not null && !IsSignedIn) return;

        int interval = Math.Max(15, _settings.PollIntervalSeconds);
        _elapsedSeconds++;
        if (_elapsedSeconds >= interval)
        {
            _elapsedSeconds = 0;
            _ = RefreshAsync();
        }
    }

    private async Task AutoSignInAsync()
    {
        if (_authService is null)
        {
            IsAutoSigningIn = false;
            return;
        }

        try
        {
            IsBusy = true;
            StatusText = "Đang đăng nhập tự động...";

            if (await _authService.TrySilentSignInAsync())
            {
                IsSignedIn = true;
                ConnectedEmail = _authService.ConnectedEmail ?? "Đã đăng nhập";
                await LoadLabelsAsync();
                await RefreshAsync();
            }
            else
            {
                StatusText = "Vui lòng đăng nhập Google để tải mail";
            }
        }
        finally
        {
            IsBusy = false;
            IsAutoSigningIn = false;
        }
    }

    [RelayCommand]
    public async Task SignInAsync()
    {
        if (_authService is null)
        {
            StatusText = "Chưa đăng ký IGmailAuthService trong DI";
            return;
        }

        try
        {
            IsBusy = true;
            StatusText = "Đang mở trình duyệt đăng nhập Google...";
            bool ok = await _authService.SignInAsync();
            if (ok)
            {
                IsSignedIn = true;
                ConnectedEmail = _authService.ConnectedEmail ?? "Đã đăng nhập";
                await LoadLabelsAsync();
                await RefreshAsync();
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Đăng nhập lỗi: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task SignOutAsync()
    {
        if (_authService is null) return;

        try
        {
            IsBusy = true;
            await _authService.SignOutAsync();
            IsSignedIn = false;
            HasLabelChoices = false;
            ConnectedEmail = "Chưa đăng nhập";
            ClearNewMailAlert();
            Messages.Clear();
            StatusText = "Đã đăng xuất";
        }
        catch (Exception ex)
        {
            StatusText = $"Đăng xuất lỗi: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task RefreshAsync()
    {
        if (IsDisposed) return;
        if (_feedSource is not null && !IsSignedIn)
        {
            Messages.Clear();
            StatusText = "Vui lòng đăng nhập Google để tải mail";
            return;
        }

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
    private void DismissAlert() => ClearNewMailAlert();

    [RelayCommand]
    private void OpenMessage(GmailMessageItem? item)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.Id)) return;

        // Mail mẫu (khi chưa nối Gmail) không có thật trên Gmail
        if (_feedSource is null) return;

        string? email = _authService?.ConnectedEmail;
        string url = string.IsNullOrWhiteSpace(email)
            ? $"https://mail.google.com/mail/u/0/#all/{item.Id}"
            : $"https://mail.google.com/mail/?authuser={Uri.EscapeDataString(email)}#all/{item.Id}";

        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

            item.IsUnread = false;
            item.IsNewArrival = false;
            if (!Messages.Any(m => m.IsNewArrival))
            {
                ClearNewMailAlert();
            }

            UpdateStatusText();
        }
        catch (Exception ex)
        {
            StatusText = $"Không mở được trình duyệt: {ex.Message}";
        }
    }

    /// <summary>
    /// Lấy nhãn thật từ Gmail. Được thì hiện dòng Mục/Nhãn,
    /// không được thì về mặc định INBOX và ẩn dòng đó.
    /// </summary>
    private async Task LoadLabelsAsync()
    {
        if (_feedSource is not IGmailLabelSource labelSource)
        {
            ResetLabelsToDefault();
            return;
        }

        try
        {
            IReadOnlyList<string> labels = await labelSource.GetLabelsAsync();
            if (labels.Count == 0)
            {
                ResetLabelsToDefault();
                return;
            }

            string current = string.IsNullOrWhiteSpace(WatchedLabelOrFolder)
                ? "INBOX"
                : WatchedLabelOrFolder.Trim();
            string keep = labels.FirstOrDefault(l => string.Equals(l, current, StringComparison.OrdinalIgnoreCase))
                          ?? "INBOX";

            _isUpdatingLabels = true;
            try
            {
                MonitoredTargets = labels;
                WatchedLabelOrFolder = keep;
            }
            finally
            {
                _isUpdatingLabels = false;
            }

            PersistSettings();
            HasLabelChoices = true;
        }
        catch
        {
            ResetLabelsToDefault();
        }
    }

    private void ResetLabelsToDefault()
    {
        _isUpdatingLabels = true;
        try
        {
            HasLabelChoices = false;
            MonitoredTargets = ["INBOX"];
            WatchedLabelOrFolder = "INBOX";
        }
        finally
        {
            _isUpdatingLabels = false;
        }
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
            }
        ];
    }

    protected override void OnDispose()
    {
        _isActive = false;
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }
}