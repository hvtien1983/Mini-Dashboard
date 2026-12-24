using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Notes;

public sealed class NotesViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private readonly INotesStore _store;

    public NotesViewModel(WidgetInstance instance, INotesStore store) : base(instance)
    {
        _store = store;
        _store.ImportLegacy(Settings.GetText(NotesDefinition.LegacyText));
    }

    public string Text
    {
        get => _store.Text;
        set
        {
            if (value == _store.Text) return;
            _store.Text = value;
            OnPropertyChanged();
        }
    }

    public double FontSize => Settings.GetNumber(NotesDefinition.FontSize);

    protected override void OnSettingChanged(string name)
    {
        if (name == NotesDefinition.FontSize) OnPropertyChanged(nameof(FontSize));
    }

    // Gỡ thẻ hoặc thoát app khi vừa gõ xong. Không để tới lúc huỷ Services: khi đó không mở được database nữa
    protected override void OnDispose() => _store.Flush();
}
