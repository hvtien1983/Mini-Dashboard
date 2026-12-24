using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Notes;

public sealed class NotesViewModel(WidgetInstance instance) : WidgetViewModelBase(instance), IFillPaneWidget
{
    // Board đã gom việc ghi database (500ms) nên lưu mỗi lần gõ là được
    public string Text
    {
        get => Settings.GetText(NotesDefinition.Text);
        set => Settings.Set(NotesDefinition.Text, value);
    }

    public double FontSize => Settings.GetNumber(NotesDefinition.FontSize);

    protected override void OnSettingChanged(string name)
    {
        switch (name)
        {
            case NotesDefinition.Text: OnPropertyChanged(nameof(Text)); break;
            case NotesDefinition.FontSize: OnPropertyChanged(nameof(FontSize)); break;
        }
    }
}
