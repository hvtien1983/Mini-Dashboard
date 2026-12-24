using System.Windows.Threading;

namespace MiniDashboard.Services;

public interface ITickService
{
    event Action<DateTime>? Tick;
    event Action<DateTime>? FastTick;
    bool Paused { get; set; }
    bool KeepAlive { get; set; }
    IDisposable RequestFastTick();
}

public sealed class TickService : ITickService, IDisposable
{
    private readonly DispatcherTimer _slow;
    private readonly DispatcherTimer _fast;
    private bool _paused;
    private bool _keepAlive;
    private bool _disposed;
    private int _fastRequestCount;

    public event Action<DateTime>? Tick;
    public event Action<DateTime>? FastTick;

    public TickService()
    {
        _slow = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _slow.Tick += (_, _) => Tick?.Invoke(DateTime.UtcNow);
        _slow.Start();

        _fast = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _fast.Tick += (_, _) => FastTick?.Invoke(DateTime.UtcNow);
    }

    public bool Paused
    {
        get => _paused;
        set
        {
            if (_paused == value) return;
            _paused = value;
            ApplyTimerState();
        }
    }

    public bool KeepAlive
    {
        get => _keepAlive;
        set
        {
            if (_keepAlive == value) return;
            _keepAlive = value;
            ApplyTimerState();
        }
    }

    private void ApplyTimerState()
    {
        if (_disposed) return;
        bool shouldRun = !_paused || _keepAlive;
        if (shouldRun)
        {
            _slow.Start();
            if (_fastRequestCount > 0)
                _fast.Start();
        }
        else
        {
            _slow.Stop();
            _fast.Stop();
        }
    }

    public IDisposable RequestFastTick()
    {
        _fastRequestCount++;

        if (_fastRequestCount == 1 && (!_paused || _keepAlive) && !_disposed)
            _fast.Start();

        return new FastTickHandle(this);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _slow.Stop();
        _fast.Stop();
    }

    private void ReleaseFastTick()
    {
        if (_fastRequestCount > 0)
            _fastRequestCount--;

        if (_fastRequestCount == 0)
            _fast.Stop();
    }

    private sealed class FastTickHandle(TickService owner) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            owner.ReleaseFastTick();
        }
    }
}
