namespace MiniDashboard.Widgets.ClipboardHistory;

public sealed class History
{
    private sealed record Removal(Clip[] Items, bool Pinned, HashSet<Guid> Before, DateTime Until);
    private readonly List<Removal> _removed = [];
    private readonly List<Clip> _pinned = [], _recent = [];
    private int _max = 20;
    public IReadOnlyList<Clip> Pinned => _pinned;
    public IReadOnlyList<Clip> Recent => _recent;
    public bool CanUndo => _removed.Count > 0;
    public const int PinLimit = 100;
    public const long ByteLimit = 200L * 1024 * 1024;

    public void Load(LoadedClips data, int max, bool keep)
    {
        _pinned.AddRange(data.Pinned);
        if (keep) _recent.AddRange(data.Recent);
        Resize(max);
    }

    public Snapshot Snapshot(bool keep, bool final = false) =>
        new([.. _pinned], [.. _recent], final ? [] : [.. _removed.SelectMany(r => r.Items)], keep);

    public void Resize(int max)
    {
        _max = Math.Clamp(max, 5, 100);
        Trim();
    }

    private void Trim()
    {
        if (_recent.Count > _max) _recent.RemoveRange(_max, _recent.Count - _max);
        long size = _recent.Sum(c => (long)(c.Image?.Bytes ?? 0));
        for (int i = _recent.Count - 1; size > ByteLimit; --i)
        {
            if (_recent[i].Image is not { } image) continue;
            size -= image.Bytes;
            _recent.RemoveAt(i);
        }
    }

    public bool Add(Clip item)
    {
        if (item.Image is null && (string.IsNullOrWhiteSpace(item.Text) || item.Text.Length > Clip.MaxText))
            return false;
        if (_pinned.Any(item.Same)) return false;
        int i = _recent.FindIndex(item.Same);
        if (i >= 0 && _recent[i].Utc > item.Utc) item = item with { Utc = _recent[i].Utc };
        if (i >= 0)
        {
            item = _recent[i] with { Utc = item.Utc };
            _recent.RemoveAt(i);
        }
        // Ảnh giải mã xong muộn vẫn nằm dưới mục được copy sau nó.
        int at = _recent.TakeWhile(c => c.Utc > item.Utc && c.Utc - item.Utc < TimeSpan.FromMinutes(1)).Count();
        _recent.Insert(at, item);
        Trim();
        return true;
    }

    public bool Toggle(Clip item, DateTime now)
    {
        if (_pinned.Remove(item))
        {
            Add(item with { Utc = now, Name = "" });
            return true;
        }
        if (_pinned.Count >= PinLimit || !_recent.Remove(item)) return false;
        _pinned.Insert(0, item);
        return true;
    }

    public string? SavePin(Clip? original, string name, string text, DateTime now)
    {
        if (original is null && _pinned.Count >= PinLimit) return "Tối đa 100 mục ghim.";
        if (original?.Image is null && (string.IsNullOrWhiteSpace(text) || text.Length > Clip.MaxText))
            return "Cần từ 1 đến 1.000.000 ký tự.";
        var pin = original ?? Clip.FromText(text, now);
        pin = pin with { Text = pin.Image is null ? text : null, Name = name.Trim() };
        if (_pinned.Any(c => c.Id != pin.Id && c.Same(pin))) return "Nội dung đã được ghim.";
        if (original is null) _pinned.Insert(0, pin);
        else
        {
            int index = _pinned.IndexOf(original);
            if (index < 0) return "Mục không còn tồn tại.";
            _pinned[index] = pin;
        }
        _recent.RemoveAll(pin.Same);
        return null;
    }

    public void Delete(Clip item, DateTime now)
    {
        bool pinned = _pinned.Contains(item);
        var source = pinned ? _pinned : _recent;
        int i = source.IndexOf(item);
        if (i < 0) return;
        _removed.Add(new([item], pinned, [.. source.Take(i).Select(c => c.Id)], now.AddSeconds(10)));
        source.RemoveAt(i);
    }

    public void Clear(DateTime now)
    {
        if (_recent.Count == 0) return;
        _removed.Add(new([.. _recent], false, [], now.AddSeconds(10)));
        _recent.Clear();
    }

    public bool Expire(DateTime now)
    {
        int count = 0;
        while (count < _removed.Count && now >= _removed[count].Until) ++count;
        if (count == 0) return false;
        _removed.RemoveRange(0, count);
        return true;
    }

    public bool Undo(DateTime now)
    {
        Expire(now);
        if (!CanUndo) return false;
        var last = _removed[^1];
        if (last.Pinned && (_pinned.Count >= PinLimit || _pinned.Any(last.Items[0].Same))) return false;
        _removed.RemoveAt(_removed.Count - 1);
        var target = last.Pinned ? _pinned : _recent;
        // Đặt ngay sau các mục vốn đứng trước và các mục copy thêm sau lúc xoá.
        int index = target.FindLastIndex(c => last.Before.Contains(c.Id)
            || !last.Pinned && c.Utc > last.Until.AddSeconds(-10)) + 1;
        foreach (var item in last.Items)
        {
            if (_pinned.Any(item.Same)) continue;
            if (last.Pinned) _recent.RemoveAll(item.Same);
            else if (_recent.Any(item.Same)) continue;   // đã copy lại sau khi xoá: giữ bản mới
            target.Insert(Math.Min(index++, target.Count), item);
        }
        Trim();
        return true;
    }
}
