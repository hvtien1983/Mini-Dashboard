using System.Collections.Concurrent;

namespace MiniDashboard.Widgets.Launcher;

/// <summary>Hàng đợi STA dành cho các thao tác đọc thông tin Shell.</summary>
internal sealed class LauncherSta(string name) : IDisposable
{
    private readonly BlockingCollection<Action> _jobs = new();
    private Thread? _thread;
    private volatile bool _stopped;

    public Task<T> RunAsync<T>(Func<T> work, CancellationToken token)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_jobs)
        {
            ObjectDisposedException.ThrowIf(_stopped, this);
            if (_thread is null)
            {
                var thread = new Thread(Consume) { Name = name, IsBackground = true };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                _thread = thread;
            }
            _jobs.Add(() =>
            {
                if (_stopped || token.IsCancellationRequested) result.TrySetCanceled();
                else
                {
                    try { result.TrySetResult(work()); }
                    catch (Exception ex) { result.TrySetException(ex); }
                }
            });
        }
        return result.Task;
    }

    private void Consume()
    {
        try
        {
            foreach (var job in _jobs.GetConsumingEnumerable()) job();
        }
        finally { _jobs.Dispose(); }
    }

    public void Dispose()
    {
        lock (_jobs)
        {
            if (_stopped) return;
            _stopped = true;
            if (_thread is null) _jobs.Dispose();
            else _jobs.CompleteAdding();
        }
        // Không giữ app sống nếu một shell extension đang chờ ổ mạng.
        _thread?.Join(150);
    }
}
