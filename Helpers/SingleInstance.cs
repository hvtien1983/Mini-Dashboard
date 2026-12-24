namespace MiniDashboard.Helpers;

public sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _signal;
    private RegisteredWaitHandle? _wait;

    private SingleInstance(Mutex mutex, EventWaitHandle signal) => (_mutex, _signal) = (mutex, signal);

    // Trả về null nếu đã có bản khác đang chạy (và báo cho bản đó hiện lên)
    public static SingleInstance? TryAcquire()
    {
        var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MiniDashboard.Show");
        var mutex = new Mutex(true, @"Local\MiniDashboard.Single", out bool isNew);
        if (isNew) return new SingleInstance(mutex, signal);

        signal.Set();
        signal.Dispose();
        mutex.Dispose();
        return null;
    }

    public void OnActivate(Action action) =>
        _wait = ThreadPool.RegisterWaitForSingleObject(_signal, (_, _) => action(), null, -1, false);

    public void Dispose()
    {
        _wait?.Unregister(null);
        _signal.Dispose();
        _mutex.Dispose();
    }
}