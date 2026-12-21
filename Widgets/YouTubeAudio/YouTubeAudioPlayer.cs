using NAudio.Wave;

namespace MiniDashboard.Widgets.YouTubeAudio;

public sealed class YouTubeAudioPlayer : IDisposable
{
    private MediaFoundationReader? _reader;
    private WaveOutEvent? _output;
    private float _volume = 0.7f;

    public event Action<Exception?>? Ended;
    public bool IsLoaded => _reader is not null;
    public bool IsPlaying => _output?.PlaybackState == PlaybackState.Playing;
    public TimeSpan Position => _reader?.CurrentTime ?? TimeSpan.Zero;
    public TimeSpan Duration => _reader?.TotalTime ?? TimeSpan.Zero;

    public float Volume
    {
        get => _volume;
        set { _volume = Math.Clamp(value, 0f, 1f); if (_output is not null) _output.Volume = _volume; }
    }

    public async Task PlayAsync(string url, CancellationToken ct)
    {
        // Mở trên thread pool: không treo UI, tránh lỗi COM giữa các luồng
        var reader = await Task.Run(() => new MediaFoundationReader(url));
        if (ct.IsCancellationRequested) { reader.Dispose(); ct.ThrowIfCancellationRequested(); }
        Stop();
        _reader = reader;
        _output = new WaveOutEvent();
        _output.Init(reader);
        _output.Volume = _volume;
        _output.PlaybackStopped += OnStopped;
        _output.Play();
    }

    public void Toggle() { if (IsPlaying) _output?.Pause(); else _output?.Play(); }

    public void Seek(double seconds)
    {
        if (_reader is not null) _reader.CurrentTime = TimeSpan.FromSeconds(seconds);
    }

    public void Stop()
    {
        if (_output is not null) _output.PlaybackStopped -= OnStopped;
        _output?.Dispose();
        _reader?.Dispose();
        _output = null;
        _reader = null;
    }

    private void OnStopped(object? sender, StoppedEventArgs e) => Ended?.Invoke(e.Exception);
    public void Dispose() => Stop();
}
