using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Channels;
using static MiniDashboard.Widgets.ClipboardHistory.ClipboardInterop;

namespace MiniDashboard.Widgets.ClipboardHistory;

internal readonly record struct Formats(uint Marker, uint Exclude, uint Ignore, uint History, uint Png)
{
    public static Formats Register()
    {
        static uint Get(string name)
        {
            uint id = RegisterClipboardFormat(name);
            return id != 0 ? id : throw new InvalidOperationException();
        }
        return new(Get("MiniDashboard.Clipboard.Source"), Get("ExcludeClipboardContentFromMonitorProcessing"),
            Get("Clipboard Viewer Ignore"), Get("CanIncludeInClipboardHistory"), Get("PNG"));
    }

    public uint Select(Func<uint, bool> has, Func<bool> allowed, bool images)
    {
        if (has(Marker) || has(Exclude) || has(Ignore) || has(Files) || (has(History) && !allowed())) return 0;
        if (has(TextFormat)) return TextFormat;
        if (!images) return 0;
        return has(Png) ? Png : has(DibV5) ? DibV5 : has(Dib) ? Dib : 0;
    }
}

public sealed class ClipboardMonitor(Action? threadStart = null) : IClipboardMonitor
{
    private sealed record Raw(long Generation, DateTime Utc, uint Format, byte[] Bytes, string? Error = null);
    private sealed class Request(byte[] first, byte[]? dib)
    {
        public readonly byte[] First = first;
        public readonly byte[]? DibBytes = dib;
        public readonly TaskCompletionSource<bool> Result = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly long Deadline = Environment.TickCount64 + 1200;
        // 0 đang chờ, 1 đã bắt đầu ghi, -1 đã huỷ.
        public int State;
        public void Cancel()
        {
            // Đã bắt đầu ghi thì Write mới biết kết quả thật.
            if (Interlocked.CompareExchange(ref State, -1, 0) == 0) Result.TrySetResult(false);
        }
    }

    private const string TooLarge = "Bỏ qua nội dung quá lớn.";
    private readonly Channel<Raw> _queue = Channel.CreateBounded<Raw>(3);
    private readonly CancellationTokenSource _stop = new();
    private readonly TaskCompletionSource<bool> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Thread? _thread;
    private nint _handle;
    private Formats _formats;
    private Request? _pending;
    private uint _last;
    private long _generation, _active;
    private volatile bool _paused, _images;
    public bool SaveImages { set => _images = value; }
    public Task<bool> Ready => _ready.Task;
    public event Action<Capture>? Received;

    public void Start(bool paused, bool images)
    {
        if (_thread != null || _stop.IsCancellationRequested) return;
        _paused = paused;
        _images = images;
        _thread = new Thread(Run) { IsBackground = true, Name = "Clipboard" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    public long SetPaused(bool paused)
    {
        _paused = true;
        var version = Interlocked.Increment(ref _generation);
        _paused = paused;
        nint h = Volatile.Read(ref _handle);
        if (!paused && h != 0) PostMessage(h, Resume, (nuint)version, (nint)GetClipboardSequenceNumber());
        return version;
    }

    private bool Current(long version) => !_stop.IsCancellationRequested && !_paused &&
        version == Volatile.Read(ref _generation);

    private void Run()
    {
        try
        {
            threadStart?.Invoke();
            using var window = new MessageWindow(DefWindowProc);
            _formats = Formats.Register();
            if (!AddClipboardFormatListener(window.Handle)) throw new InvalidOperationException();
            try
            {
                Volatile.Write(ref _handle, window.Handle);
                _active = Volatile.Read(ref _generation);
                _last = GetClipboardSequenceNumber();
                _ = Task.Run(DecodeAsync);
                _ready.TrySetResult(true);
                while (!_stop.IsCancellationRequested && GetMessage(out var msg, 0, 0, 0) > 0)
                {
                    if (_stop.IsCancellationRequested) break;
                    if (msg.Window != window.Handle) { DispatchMessage(ref msg); continue; }
                    switch (msg.Id)
                    {
                        case Resume:
                            _active = (long)msg.W;
                            _last = (uint)msg.L;
                            // Lần copy ngay sau khi bấm Tiếp tục có thể đã tới trước thông báo này.
                            if (Current(_active) && GetClipboardSequenceNumber() != _last) Read(_active);
                            break;
                        case Update:
                            if (Current(_active)) Read(_active);
                            break;
                        case Wake:
                            if (Volatile.Read(ref _pending) is { } request) Write(request);
                            break;
                        default: DispatchMessage(ref msg); break;
                    }
                }
            }
            finally
            {
                Volatile.Write(ref _handle, 0);
                RemoveClipboardFormatListener(window.Handle);
            }
        }
        catch
        {
            if (!_stop.IsCancellationRequested)
                Received?.Invoke(new(Volatile.Read(ref _generation), null, "Không theo dõi được clipboard."));
        }
        finally
        {
            _ready.TrySetResult(false);
            _queue.Writer.TryComplete();
            Volatile.Read(ref _pending)?.Cancel();
        }
    }

    private bool Open(Func<bool> valid)
    {
        for (int i = 0; i < 5 && valid(); ++i)
        {
            if (OpenClipboard(_handle)) return true;
            if (i < 4) Thread.Sleep(50);
        }
        return false;
    }

    private bool Allowed()
    {
        nint mem = GetClipboardData(_formats.History);
        if (mem == 0 || GlobalSize(mem) < 4) return false;
        nint ptr = GlobalLock(mem);
        if (ptr == 0) return false;
        try { return Marshal.ReadInt32(ptr) != 0; }
        finally { GlobalUnlock(mem); }
    }

    private byte[]? CopyRaw(uint format)
    {
        nint mem = GetClipboardData(format);
        if (mem == 0) return null;
        long size = checked((long)GlobalSize(mem));
        if (size < 2) return null;
        nint ptr = GlobalLock(mem);
        if (ptr == 0) return null;
        try
        {
            int count;
            if (format == TextFormat)
                count = (int)Math.Min(size & ~1L, (Clip.MaxText + 1) * 2);
            else
            {
                byte[] head = new byte[(int)Math.Min(size, 136)];
                Marshal.Copy(ptr, head, 0, head.Length);
                count = ImageCodec.Length(head, size, format == _formats.Png);
            }
            byte[] bytes = new byte[count];
            Marshal.Copy(ptr, bytes, 0, count);
            return bytes;
        }
        finally { GlobalUnlock(mem); }
    }

    private void Read(long version)
    {
        // Excel làm trống clipboard rồi mới mở lại để ghi: mở đọc giữa chừng sẽ làm nó báo lỗi, mất lần copy.
        if (_formats.Select(IsClipboardFormatAvailable, () => true, _images) == 0) return;
        if (!Open(() => Current(version))) return;
        Raw? raw = null;
        try
        {
            uint seq = GetClipboardSequenceNumber();
            if (seq == _last || !Current(version)) return;
            _last = seq;
            uint format = _formats.Select(IsClipboardFormatAvailable, () => Current(version) && Allowed(), _images);
            if (format == 0 || !Current(version) || seq != GetClipboardSequenceNumber()) return;
            try
            {
                // PNG hoặc DIBV5 có phần đầu hỏng thì thử định dạng ảnh kế tiếp của cùng lần copy.
                uint[] formats = format == TextFormat ? [format] : [_formats.Png, DibV5, Dib];
                foreach (uint f in formats)
                {
                    if (!Current(version) || seq != GetClipboardSequenceNumber()) return;
                    if (!IsClipboardFormatAvailable(f)) continue;
                    try
                    {
                        if (CopyRaw(f) is not { } data) continue;
                        raw = new(version, DateTime.UtcNow, f, data);
                        break;
                    }
                    catch (InvalidDataException) { }
                }
            }
            catch (OverflowException) { raw = new(version, default, 0, [], TooLarge); }
            catch { return; }
            if (seq != GetClipboardSequenceNumber()) return;
        }
        finally { CloseClipboard(); }
        if (raw is not null && Current(version))
            _queue.Writer.WriteAsync(raw, _stop.Token).AsTask().GetAwaiter().GetResult();
    }

    private async Task DecodeAsync()
    {
        while (await _queue.Reader.WaitToReadAsync().ConfigureAwait(false))
            while (_queue.Reader.TryRead(out var raw))
                Decode(raw);
    }

    private void Decode(Raw raw)
    {
        if (!Current(raw.Generation)) return;
        Clip? item = null;
        string? error = raw.Error;
        try
        {
            if (raw.Format == TextFormat)
            {
                string text = Encoding.Unicode.GetString(raw.Bytes);
                int end = text.IndexOf('\0');
                if (end >= 0) text = text[..end];
                if (text.Length > Clip.MaxText) error = TooLarge;
                else if (!string.IsNullOrWhiteSpace(text)) item = Clip.FromText(text, raw.Utc);
            }
            else if (error == null)
                item = new(Guid.NewGuid(), raw.Utc, null, ImageCodec.Decode(raw.Bytes, raw.Format == _formats.Png));
        }
        catch (OverflowException) { error = TooLarge; }
        catch { error = "Không mở được ảnh."; }
        if (Current(raw.Generation) && (item != null || error != null))
            Received?.Invoke(new(raw.Generation, item, error));
    }

    public async Task<bool> WriteAsync(string? text, byte[]? png)
    {
        if (_stop.IsCancellationRequested || _thread is null) return false;
        try
        {
            if (!await Ready.WaitAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false)) return false;
            var req = await Task.Run(() => text != null
                ? new Request(Encoding.Unicode.GetBytes(text + '\0'), null)
                : new Request(png!, ImageCodec.ToDib(png!))).WaitAsync(TimeSpan.FromSeconds(5), _stop.Token)
                .ConfigureAwait(false);
            if (Interlocked.CompareExchange(ref _pending, req, null) != null) return false;
            try
            {
                var handle = Volatile.Read(ref _handle);
                if (_stop.IsCancellationRequested || handle == 0 || !PostMessage(handle, Wake, 0, 0)) return false;
                using var timeout = new CancellationTokenSource(1200);
                using var registration = timeout.Token.Register(req.Cancel);
                return await req.Result.Task.ConfigureAwait(false);
            }
            finally { Interlocked.CompareExchange(ref _pending, null, req); }
        }
        catch { return false; }
    }

    private void Write(Request req)
    {
        bool Valid() => !_stop.IsCancellationRequested && Environment.TickCount64 < req.Deadline
            && Volatile.Read(ref req.State) == 0;
        bool ok = false;
        try
        {
            // Cấp phát trước: đã xoá clipboard cũ thì phải đặt được dữ liệu mới.
            using var marker = new Block(_formats.Marker, [1]);
            using var first = new Block(req.DibBytes is null ? TextFormat : _formats.Png, req.First);
            using var dib = req.DibBytes is null ? null : new Block(Dib, req.DibBytes);
            if (!Open(Valid)) return;
            try
            {
                if (!Valid() || Interlocked.CompareExchange(ref req.State, 1, 0) != 0) return;
                // Từ đây không huỷ giữa chừng, kể cả khi chủ cũ làm chậm EmptyClipboard: dừng lại sẽ để clipboard trống.
                if (EmptyClipboard()) ok = marker.Put() & first.Put() & (dib?.Put() ?? true);
            }
            finally { CloseClipboard(); }
        }
        catch { ok = false; }
        finally { req.Result.TrySetResult(ok); }
    }

    public void Stop()
    {
        _stop.Cancel();
        Volatile.Read(ref _pending)?.Cancel();
        nint handle = Volatile.Read(ref _handle);
        if (handle != 0) PostMessage(handle, Wake, 0, 0);
        if (_thread is { IsAlive: true } && Thread.CurrentThread != _thread) _thread.Join(120);
    }
}
