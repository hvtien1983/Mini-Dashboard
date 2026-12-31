using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniDashboard.Controls;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Widgets.Launcher;

public sealed partial class LauncherViewModel : WidgetViewModelBase, IFillPaneWidget
{
    private readonly ILauncherStore _store;
    private readonly ILauncherRunner _runner;
    private readonly ILauncherShell _shell;
    private readonly Dispatcher? _dispatcher = Dispatcher.FromThread(Thread.CurrentThread);
    private readonly CancellationTokenSource _lifetime = new();
    private CancellationTokenSource? _visible;
    private bool _dirty;
    private readonly TimeProvider _clock;
    private DateTime _deletedAt;
    private (LauncherGroup Group, int Index, LauncherItem Item)? _deleted;

    public LauncherViewModel(WidgetInstance instance, ILauncherStore store, ILauncherRunner runner,
        ILauncherShell shell, TimeProvider? clock = null) : base(instance)
    {
        _clock = clock ?? TimeProvider.System;
        _store = store;
        _runner = runner;
        _shell = shell;
        try
        {
            var data = store.Load();
            Groups = data.Groups;
            _notice = data.Warning;
            CanEdit = true;
        }
        catch (Exception ex)
        {
            Groups = [new()];
            _storageError = ex is NotSupportedException ? "Phiên bản dữ liệu chưa được hỗ trợ."
                : "Không thể đọc hoặc sao lưu dữ liệu. Đã khoá chỉnh sửa.";
        }
    }

    public ObservableCollection<LauncherGroup> Groups { get; }
    public bool CanEdit { get; }
    public bool IsEmpty => CanEdit && Groups.Count == 1 && Groups[0].Items.Count == 0;
    public bool ShowGrid => !IsEmpty;
    public double IconSize => Settings.GetNumber(LauncherDefinition.IconSize);
    public double TileWidth => Math.Max(60, IconSize + 14);
    public bool ShowLabels => Settings.GetBool(LauncherDefinition.ShowLabels);
    public string Message => _storageError.Length == 0 ? _notice :
        _notice.Length == 0 ? _storageError : $"{_storageError} · {_notice}";
    public bool HasMessage => Message.Length != 0;

    private string _notice = "";
    private string _storageError = "";

    private void Notify(string notice)
    {
        _notice = notice;
        OnPropertyChanged(nameof(Message));
        OnPropertyChanged(nameof(HasMessage));
    }

    private void Changed(string notice = "")
    {
        _dirty = true;
        Flush();
        Notify(notice);
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ShowGrid));
        RefreshIcons();
    }

    private void Flush()
    {
        if (!_dirty || !CanEdit) return;
        try
        {
            _store.Save(Groups);
            _dirty = false;
            _storageError = "";
        }
        catch (Exception) { _storageError = "Chưa lưu được thay đổi. Sẽ thử lại."; }
    }

    public override void OnShown()
    {
        if (IsDisposed || _visible is not null) return;
        _visible = new();
        RefreshIcons();
        if (PageIndex == 2) _ = LoadAppsAsync();
    }

    public override void OnHidden()
    {
        _visible?.Cancel();
        _visible?.Dispose();
        _visible = null;
        // Đừng gắn lại tác vụ của lượt hiện cũ khi View mới được nạp trước lúc STA nhận huỷ.
        foreach (var key in _icons.Where(pair => !pair.Value.IsCompletedSuccessfully || pair.Value.Result is null).Select(pair => pair.Key).ToArray())
            _icons.Remove(key);
    }

    protected override void OnDispose()
    {
        OnHidden();
        _lifetime.Cancel();
        _lifetime.Dispose();
        Flush();
    }

    protected override void OnSettingChanged(string name)
    {
        if (name == LauncherDefinition.ShowLabels) OnPropertyChanged(nameof(ShowLabels));
        if (name != LauncherDefinition.IconSize) return;
        OnPropertyChanged(nameof(IconSize));
        OnPropertyChanged(nameof(TileWidth));
        RefreshIcons();
    }

    public override void OnTick(DateTime nowUtc)
    {
        if (IsDisposed) return;
        if (_deleted is null) return;
        if (nowUtc - _deletedAt >= TimeSpan.FromSeconds(10)) ClearUndo();
    }

    [ObservableProperty] private int _pageIndex;
    [ObservableProperty] private LauncherEditor _editor = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMoveUp), nameof(CanMoveDown))]
    private int _groupPosition;

    public bool CanMoveUp => GroupPosition > 1;
    public bool CanMoveDown => GroupPosition > 0 && GroupPosition < Groups.Count - 1;

    [RelayCommand] private void AddItem() => BeginEdit(new LauncherEditor(Groups[0]));
    [RelayCommand] private void EditItem(LauncherItem item) => BeginEdit(new LauncherEditor(FindGroup(item), item));
    [RelayCommand] private void AddGroup() => BeginEdit(new LauncherEditor(isGroup: true));
    [RelayCommand] private void EditGroup(LauncherGroup group) => BeginEdit(new LauncherEditor(group, isGroup: true));
    [RelayCommand] private void Cancel() => PageIndex = 0;
    [RelayCommand] private void MoveUp() { if (CanMoveUp) GroupPosition--; }
    [RelayCommand] private void MoveDown() { if (CanMoveDown) GroupPosition++; }

    private LauncherGroup? FindGroup(LauncherItem item) => Groups.FirstOrDefault(g => g.Items.Contains(item));

    private void BeginEdit(LauncherEditor editor)
    {
        if (!CanEdit || IsDisposed) return;
        Editor = editor;
        GroupPosition = editor.Group is { } group ? Groups.IndexOf(group) : 0;
        OnPropertyChanged(nameof(CanMoveDown));
        PageIndex = 1;
    }

    [RelayCommand]
    private void Save()
    {
        if (!CanEdit || IsDisposed) return;
        if (Editor.IsGroup)
        {
            string name = Editor.Name.Trim();
            if (name.Length == 0)
            {
                Editor.Error = "Nhập tên nhóm.";
                return;
            }
            if (Editor.Group is not { } group) Groups.Add(new LauncherGroup { Name = name });
            else
            {
                int old = Groups.IndexOf(group);
                if (old <= 0) return;
                group.Name = name;
                if (old != GroupPosition) Groups.Move(old, GroupPosition);
            }
        }
        else
        {
            if (Editor.Build() is not { } item || Editor.Group is not { } group || !Groups.Contains(group)) return;
            if (group.Items.Any(i => i != Editor.Source && i.SameAction(item)))
            {
                Editor.Error = "Nút đã có trong nhóm.";
                return;
            }
            if (Editor.Source is not { } source) group.Items.Add(item);
            else if (FindGroup(source) is { } old)
            {
                if (old == group) group.Items[group.Items.IndexOf(source)] = item;
                else
                {
                    old.Items.Remove(source);
                    group.Items.Add(item);
                }
            }
        }
        PageIndex = 0;
        Changed();
    }

    [RelayCommand]
    public void DeleteGroup(LauncherGroup group)
    {
        if (IsDisposed || !CanEdit || Groups.IndexOf(group) <= 0) return;
        var home = Groups[0];
        if (_deleted is { } deleted && deleted.Group == group)
            _deleted = (home, home.Items.Count + deleted.Index, deleted.Item);
        foreach (var item in group.Items) home.Items.Add(item);
        group.Items.Clear();
        Groups.Remove(group);
        PageIndex = 0;
        Changed();
    }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanUndo))] private string _undoText = "";
    public bool CanUndo => UndoText.Length > 0;

    [RelayCommand]
    public void DeleteItem(LauncherItem item)
    {
        if (IsDisposed || !CanEdit || FindGroup(item) is not { } group) return;
        _deleted = (group, group.Items.IndexOf(item), item);
        _deletedAt = _clock.GetUtcNow().UtcDateTime;
        group.Items.Remove(item);
        UndoText = $"Đã xoá {item.Name}";
        Changed();
    }

    private void ClearUndo()
    {
        _deleted = null;
        UndoText = "";
    }

    [RelayCommand]
    public void Undo()
    {
        if (IsDisposed || _deleted is not { } deleted) return;
        var group = Groups.Contains(deleted.Group) ? deleted.Group : Groups[0];
        group.Items.Insert(Math.Min(deleted.Index, group.Items.Count), deleted.Item);
        ClearUndo();
        Changed();
    }

    /// <summary>slot là khe trước nút thứ slot trong danh sách khi chưa nhấc nút nguồn.</summary>
    public bool MoveItem(LauncherItem item, LauncherGroup target, int slot)
    {
        if (IsDisposed || !CanEdit || !Groups.Contains(target) || FindGroup(item) is not { } source) return false;
        slot = Math.Clamp(slot, 0, target.Items.Count);
        if (source == target)
        {
            int old = source.Items.IndexOf(item);
            if (slot > old) slot--;
            if (slot == old) return true;
            source.Items.Move(old, slot);
        }
        else
        {
            if (target.Items.Any(item.SameAction))
            {
                Notify("Nút đã có trong nhóm.");
                return false;
            }
            source.Items.Remove(item);
            target.Items.Insert(slot, item);
        }
        Changed();
        return true;
    }
}
