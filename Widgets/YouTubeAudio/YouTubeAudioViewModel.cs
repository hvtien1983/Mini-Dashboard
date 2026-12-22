using System.Collections.ObjectModel;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Helpers;
using MiniDashboard.Models;
using YoutubeExplode;
using YoutubeExplode.Videos;
using YoutubeExplode.Videos.Streams;

namespace MiniDashboard.Widgets.YouTubeAudio;

public partial class TrackItem : ObservableObject
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Info { get; set; } = "";

    [ObservableProperty]
    [property: JsonIgnore]
    private bool _isCurrent;
}

public partial class YouTubeAudioViewModel : WidgetViewModelBase
{
    private static readonly string StorePath = Path.Combine(AppPaths.DataDir, "youtube-audio.json");

    private YoutubeClient _youtube = new();
    private readonly YouTubeAudioPlayer _player = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private CancellationTokenSource? _loading;
    private TrackItem? _current;
    private double _position;
    private bool _isSeeking;

    public ObservableCollection<TrackItem> Tracks { get; } = new();

    [ObservableProperty] private string _link = "";
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private string _nowPlaying = "Chưa phát bài nào";
    [ObservableProperty] private string _timeText = "";
    [ObservableProperty] private double _duration = 1;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(PlayGlyph))] private bool _isPlaying;

    public string PlayGlyph => IsPlaying ? "\uE769" : "\uE768";

    public double Position
    {
        get => _position;
        set { _position = value; if (!_isSeeking) _player.Seek(value); OnPropertyChanged(); }
    }

    public bool IsSeeking
    {
        get => _isSeeking;
        set { _isSeeking = value; if (!value) _player.Seek(_position); }
    }

    public double Volume
    {
        get => _player.Volume;
        set { _player.Volume = (float)value; OnPropertyChanged(); }
    }

    public YouTubeAudioViewModel(WidgetInstance instance) : base(instance)
    {
        _timer.Tick += (_, _) => Refresh();
        _player.Ended += error =>
        {
            IsPlaying = false;
            if (error is null) NextCommand.Execute(null);
            else Status = "Mất kết nối luồng âm thanh. Bấm lại bài để phát.";
        };
        Load();
    }

    [RelayCommand]
    private async Task AddAsync()
    {
        var id = VideoId.TryParse(Link.Trim());
        if (id is null) { Status = "Link YouTube không hợp lệ."; return; }
        if (Tracks.Any(t => t.Id == id.Value.Value)) { Status = "Link này đã có trong danh sách."; return; }
        try
        {
            Status = "Đang lấy thông tin...";
            var video = await _youtube.Videos.GetAsync(id.Value);
            Tracks.Add(new TrackItem
            {
                Id = id.Value.Value,
                Title = video.Title,
                Info = $"{video.Author.ChannelTitle}, {(video.Duration is { } d ? Format(d) : "trực tiếp")}"
            });
            Link = "";
            Status = "";
            Save();
        }
        catch (Exception ex) { Status = "Không thêm được: " + ex.Message; }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task PlayAsync(TrackItem? track)
    {
        if (track is null) return;
        _loading?.Cancel();
        var cts = _loading = new CancellationTokenSource();
        _player.Stop();
        SetCurrent(track);
        Status = "Đang tải âm thanh...";
        try
        {
            var manifest = await GetManifestAsync(track.Id, cts.Token);
            // Chỉ luồng âm thanh MP4/AAC, ưu tiên tiếng gốc rồi tới bitrate cao
            var stream = manifest.GetAudioOnlyStreams()
                .Where(s => s.Container == Container.Mp4)
                .OrderByDescending(s => s.IsAudioLanguageDefault != false)
                .ThenByDescending(s => s.Bitrate.BitsPerSecond)
                .FirstOrDefault() ?? throw new InvalidOperationException("Video không có luồng âm thanh phù hợp.");
            await _player.PlayAsync(stream.Url, cts.Token);
            Duration = Math.Max(1, _player.Duration.TotalSeconds);
            Status = "";
            Refresh();
            _timer.Start();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested) { }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            if (!cts.IsCancellationRequested) Status = "YouTube đang từ chối yêu cầu (403). Thử lại sau ít phút.";
        }
        catch (Exception ex)
        {
            if (!cts.IsCancellationRequested) Status = "Không phát được: " + ex.Message;
        }
    }

    // YouTube đôi khi từ chối "visitor" mà YoutubeExplode giữ trong client, làm mọi video đều 403
    // cho tới khi khởi động lại app. Gặp 403 thì bỏ client cũ, tạo client mới rồi thử lại.
    private async Task<StreamManifest> GetManifestAsync(VideoId id, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { return await _youtube.Videos.Streams.GetManifestAsync(id, ct); }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden && attempt < 3)
            {
                Status = $"YouTube từ chối (403), thử lại lần {attempt}...";
                _youtube = new YoutubeClient();
            }
        }
    }

    [RelayCommand]
    private void Toggle()
    {
        if (!_player.IsLoaded) { PlayCommand.Execute(_current ?? Tracks.FirstOrDefault()); return; }
        _player.Toggle();
        IsPlaying = _player.IsPlaying;
    }

    [RelayCommand] private void Next() => Step(1);
    [RelayCommand] private void Previous() => Step(-1);

    private void Step(int delta)
    {
        if (Tracks.Count == 0) return;
        var i = _current is null ? 0 : (Tracks.IndexOf(_current) + delta + Tracks.Count) % Tracks.Count;
        PlayCommand.Execute(Tracks[i]);
    }

    [RelayCommand]
    private void Remove(TrackItem? track)
    {
        if (track is null) return;
        if (track == _current)
        {
            _loading?.Cancel();
            _player.Stop();
            SetCurrent(null);
            Status = "";
        }
        Tracks.Remove(track);
        Save();
    }

    private void SetCurrent(TrackItem? track)
    {
        if (_current is not null) _current.IsCurrent = false;
        _current = track;
        if (track is not null) track.IsCurrent = true;
        NowPlaying = track?.Title ?? "Chưa phát bài nào";
        IsPlaying = false;
        _position = 0;
        OnPropertyChanged(nameof(Position));
        TimeText = "";
    }

    private void Refresh()
    {
        if (!_player.IsLoaded) return;
        IsPlaying = _player.IsPlaying;
        if (IsSeeking || !IsPlaying) return;
        _position = _player.Position.TotalSeconds;
        OnPropertyChanged(nameof(Position));
        TimeText = $"{Format(_player.Position)} / {Format(_player.Duration)}";
    }

    private static string Format(TimeSpan t) => t.ToString(t.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss");

    private void Load()
    {
        if (!File.Exists(StorePath)) return;
        try
        {
            foreach (var t in JsonSerializer.Deserialize<List<TrackItem>>(File.ReadAllText(StorePath)) ?? new())
                Tracks.Add(t);
        }
        catch (Exception)
        {
            File.Copy(StorePath, StorePath + ".bak", true); // giữ lại file lỗi, không để bị ghi đè mất
            Status = "Không đọc được danh sách đã lưu (đã sao ra file .bak).";
        }
    }

    private void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(StorePath)!);
        File.WriteAllText(StorePath, JsonSerializer.Serialize(Tracks));
    }

    // Thu xuống tray vẫn phát nhạc, chỉ ngừng cập nhật giao diện
    public override void OnShown() { Refresh(); _timer.Start(); }
    public override void OnHidden() => _timer.Stop();

    protected override void OnDispose()
    {
        _timer.Stop();
        _loading?.Cancel();
        _player.Dispose();
    }
    // Tin "đang xử lý" hiện chữ phụ thường, mọi tin khác coi là lỗi (WarnBrush)
    private static bool IsInfo(string s) => s.StartsWith("Đang") || s.Contains("thử lại lần");
    public string InfoText => IsInfo(Status) ? Status : "";
    public string ErrorText => IsInfo(Status) ? "" : Status;
    partial void OnStatusChanged(string value)
    {
        OnPropertyChanged(nameof(InfoText));
        OnPropertyChanged(nameof(ErrorText));
    }
}