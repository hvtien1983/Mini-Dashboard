using CommunityToolkit.Mvvm.ComponentModel;
using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Notes;

public sealed partial class NotesViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private readonly NotesSettings _settings;

    [ObservableProperty] private string _text = "";

    public NotesViewModel(WidgetInstance instance) : base(instance)
    {
        _settings = GetSettings<NotesSettings>();
        _text = _settings.Text;   // gán field để không lưu ngay lúc tạo
    }

    // Board đã gom việc ghi database (500ms) nên gọi mỗi lần gõ là được
    partial void OnTextChanged(string value)
    {
        _settings.Text = value;
        SaveSettings(_settings);
    }
}