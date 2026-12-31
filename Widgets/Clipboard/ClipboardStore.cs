using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace MiniDashboard.Widgets.ClipboardHistory;

public sealed class ClipboardStore(string directory) : IClipboardStore
{
    private sealed record Document(int Version, Clip[] Pinned, Clip[] Recent);
    private string Index => Path.Combine(directory, "items.dat");
    private string FileOf(Guid id) => Path.Combine(directory, $"{id}.img");
    private readonly object _gate = new();
    private Task _tail = Task.CompletedTask;
    private CancellationTokenSource? _delay;
    private bool _writable;
    // Lượt ghi gần nhất bị lỗi: gỡ rồi thêm lại thẻ không được mất.
    private Snapshot? _unsaved;
    private readonly HashSet<Guid> _known = [];

    // Cả đọc ảnh và tải lại thẻ phải xếp sau lần ghi trước.
    private Task<T> Queue<T>(Func<Task<T>> work)
    {
        lock (_gate)
        {
            var task = _tail.ContinueWith(_ => work(), CancellationToken.None,
                TaskContinuationOptions.None, TaskScheduler.Default).Unwrap();
            _tail = task.ContinueWith(static _ => { }, TaskScheduler.Default);
            return task;
        }
    }

    public Task<LoadedClips> LoadAsync() => Queue(() => Task.FromResult(Load()));
    public Task<byte[]> ReadAsync(Clip item) =>
        Queue(() => Task.FromResult(item.Image?.Png ?? Read(FileOf(item.Id))));

    // Phần mềm diệt virus hoặc sao lưu có thể đang giữ file lúc khởi động.
    private byte[] ReadIndex()
    {
        for (int i = 0; ; i++)
        {
            try { return Read(Index); }
            catch (Exception ex) when (i < 5 && ex is not FileNotFoundException
                && ex is IOException or UnauthorizedAccessException) { Thread.Sleep(200); }
        }
    }

    private static byte[] Read(string file) =>
        ProtectedData.Unprotect(File.ReadAllBytes(file), null, DataProtectionScope.CurrentUser);

    private static void Write(string file, byte[] bytes)
    {
        string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temp, ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser));
            File.Move(temp, file, true);
        }
        finally { File.Delete(temp); }
    }

    private LoadedClips Load()
    {
        if (_unsaved is { } unsaved)
        {
            try { Save(unsaved); }
            catch
            {
                // Lịch sử của bản tắt lưu chỉ được ở RAM, không chuyển sang thẻ mới.
                return new(unsaved.Pinned, unsaved.Keep ? unsaved.Recent : [], "Không lưu được clipboard.", true);
            }
        }
        _writable = false;
        _known.Clear();
        Directory.CreateDirectory(directory);
        Document doc;
        try
        {
            doc = JsonSerializer.Deserialize<Document>(ReadIndex()) ?? throw new JsonException();
            if (doc.Version != 1 || doc.Pinned is null || doc.Recent is null) throw new JsonException();
            HashSet<Guid> ids = [];
            foreach (var c in doc.Pinned.Concat(doc.Recent))
                if (c is null || c.Id == Guid.Empty || !ids.Add(c.Id) || c.Name is null ||
                    (c.Image is null ? string.IsNullOrWhiteSpace(c.Text) || c.Text.Length > Clip.MaxText :
                        c.Text != null || c.Image.Hash is not { Length: 64 } || c.Image.Bytes <= 0 ||
                        c.Image.Width <= 0 || c.Image.Height <= 0 || (long)c.Image.Width * c.Image.Height > 40_000_000))
                    throw new JsonException();
        }
        catch (FileNotFoundException) { doc = new(1, [], []); }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            // Đổi tên thất bại thì kho vẫn bị khoá ghi.
            string bad = Index + ".bad";
            if (File.Exists(bad)) bad = Index + "." + Guid.NewGuid().ToString("N") + ".bad";
            File.Move(Index, bad);
            _writable = true;
            return new([], [], "Kho bị lỗi, đã giữ bản .bad.");
        }

        string? warning = null;
        bool Preview(Clip c)
        {
            if (c.Image is null) return true;
            _known.Add(c.Id);
            try
            {
                var png = Read(FileOf(c.Id));
                if (png.Length != c.Image.Bytes) throw new InvalidDataException();
                c.Image.Thumbnail = ImageCodec.Preview(png);
                return true;
            }
            catch (Exception ex)
            {
                warning = "Không mở được ảnh.";
                // Chỉ bỏ ảnh đã mất hoặc hỏng; file đang bị khoá thì giữ lại, lần sau đọc được.
                return ex is not (FileNotFoundException or CryptographicException or InvalidDataException
                    or FileFormatException or OverflowException) && ex is IOException or UnauthorizedAccessException;
            }
        }

        foreach (var c in doc.Pinned) Preview(c);
        var recent = doc.Recent.Where(Preview).ToArray();
        // Các ảnh chưa xác định có thể thuộc bản .bad cần phục hồi.
        if (!Directory.EnumerateFiles(directory, "items.dat*.bad").Any())
        {
            foreach (var path in Directory.EnumerateFiles(directory, "*.img"))
                if (Guid.TryParse(Path.GetFileNameWithoutExtension(path), out var id) && !_known.Contains(id))
                    try { File.Delete(path); } catch { warning = "Không dọn được ảnh cũ."; }
        }
        _writable = true;
        return new(doc.Pinned, recent, warning);
    }

    public Task SaveAsync(Snapshot state, bool immediately)
    {
        lock (_gate)
        {
            _delay?.Cancel();
            var wait = _delay = immediately ? null : new CancellationTokenSource();
            return Queue(async () =>
            {
                if (wait != null)
                {
                    try { await Task.Delay(500, wait.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) { return false; }
                    finally
                    {
                        lock (_gate)
                        {
                            if (_delay == wait) _delay = null;
                            wait.Dispose();
                        }
                    }
                }
                Save(state);
                return true;
            });
        }
    }

    private void Save(Snapshot state)
    {
        if (!_writable) throw new IOException();
        _unsaved = state;
        var doc = new Document(1, state.Pinned, state.Keep ? state.Recent : []);
        var disk = doc.Pinned.Concat(doc.Recent).Where(c => c.Image != null).ToArray();
        var preserve = disk.Select(c => c.Id).ToHashSet();
        foreach (var c in state.Retained)
            if (c.Image != null && _known.Contains(c.Id)) preserve.Add(c.Id);

        // Lấy bản nén trước khi chuyển ảnh gần đây sang chế độ chỉ ở RAM.
        bool pending = false;
        if (!state.Keep)
        {
            foreach (var c in state.Recent)
            {
                if (c.Image is not { Png: null } image) continue;
                try { image.Png = Read(FileOf(c.Id)); }
                catch (FileNotFoundException) { }
                catch
                {
                    // Không chặn việc lưu mục ghim; giữ file là bản duy nhất, lượt sau chuyển tiếp.
                    pending = true;
                    if (_known.Contains(c.Id)) preserve.Add(c.Id);
                }
            }
        }

        foreach (var c in disk)
        {
            if (c.Image!.Png is not { } png) continue;
            if (!_known.Contains(c.Id) || !File.Exists(FileOf(c.Id)))
            {
                Write(FileOf(c.Id), png);
                _known.Add(c.Id);
            }
        }

        // Không xoá ảnh hoặc bỏ bản trong RAM khi chưa thay được chỉ mục.
        Write(Index, JsonSerializer.SerializeToUtf8Bytes(doc));
        _unsaved = null;
        foreach (var c in disk) c.Image!.Png = null;
        foreach (var id in _known.Except(preserve).ToArray())
        {
            try { File.Delete(FileOf(id)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) 
            {
                pending = true;   // lượt sau xoá tiếp
                continue;
            }
            _known.Remove(id);
        }
        if (pending) throw new IOException();
    }
}
