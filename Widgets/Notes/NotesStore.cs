using System.Diagnostics;
using System.Windows.Threading;
using MiniDashboard.Services;

namespace MiniDashboard.Widgets.Notes;

public interface INotesStore
{
    string Text { get; set; }

    /// <summary>Nhận nội dung bản cũ lưu trong settings của thẻ; chỉ có tác dụng khi kho chưa từng có nội dung.</summary>
    void ImportLegacy(string text);

    /// <summary>Ghi ngay phần vừa gõ còn đang chờ.</summary>
    void Flush();
}

/// <summary>Lưu riêng, không trong settings của thẻ: gỡ widget rồi thêm lại vẫn còn. Chỉ dùng trên luồng giao diện.</summary>
public sealed class NotesStore : INotesStore
{
    private const string Key = "notes.text";

    private readonly IAppSettingsStore _store;
    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private string? _text;   // null: chưa từng lưu; "" là người dùng đã xoá hết chữ

    public NotesStore(IAppSettingsStore store)
    {
        _store = store;
        _text = store.Get(Key);
        _debounce.Tick += (_, _) => Flush();
    }

    public string Text
    {
        get => _text ?? "";
        set
        {
            if (value == Text) return;
            _text = value;
            _debounce.Stop();
            _debounce.Start();
        }
    }

    public void ImportLegacy(string text)
    {
        if (_text is null) Text = text;
    }

    public void Flush()
    {
        if (!_debounce.IsEnabled) return;
        try
        {
            _store.Set(Key, Text);
            _debounce.Stop();
        }
        catch (Exception ex)
        {
            // Timer vẫn chạy nên sẽ tự ghi lại
            Debug.WriteLine($"Ghi chú: chưa lưu được nội dung: {ex}");
        }
    }
}
