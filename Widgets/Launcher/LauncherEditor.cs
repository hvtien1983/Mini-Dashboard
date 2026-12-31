using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MiniDashboard.Widgets.Launcher;

/// <summary>Bản nháp độc lập. Chỉ áp dụng vào nhóm khi bấm Lưu.</summary>
public sealed partial class LauncherEditor : ObservableObject
{
    public static IReadOnlyList<string> Kinds { get; } = ["Ứng dụng", "File hoặc exe", "Thư mục", "Link", "Lệnh"];
    public static IReadOnlyList<string> Modes { get; } = ["Giữ cửa sổ", "Xong thì đóng", "Chạy ẩn"];

    public LauncherItem? Source { get; }
    public bool IsGroup { get; }
    public bool IsItem => !IsGroup;
    public bool ExistingGroup => IsGroup && Group is not null;
    public string Heading => IsGroup ? ExistingGroup ? "Sửa nhóm" : "Thêm nhóm"
        : Source is null ? "Thêm nút" : "Sửa nút";

    public LauncherEditor(LauncherGroup? group = null, LauncherItem? source = null, bool isGroup = false)
    {
        IsGroup = isGroup;
        Source = source;
        Group = group;
        KindIndex = (int)(source?.Kind ?? LauncherKind.File);
        Name = isGroup ? group?.Name ?? "" : source?.Name ?? "";
        Target = source?.Target ?? "";
        Arguments = source?.Arguments ?? "";
        WorkingDirectory = source?.WorkingDirectory ?? "";
        Symbol = source?.Symbol ?? "";
        ModeIndex = (int)(source?.Mode ?? CommandMode.KeepOpen);
    }

    [ObservableProperty] private LauncherGroup? _group;
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _target = "";
    [ObservableProperty] private string _arguments = "";
    [ObservableProperty] private string _workingDirectory = "";
    [ObservableProperty] private string _symbol = "";
    [ObservableProperty] private int _modeIndex;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasError))] private string _error = "";
    public bool HasError => Error.Length != 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsApp), nameof(IsFile), nameof(IsCommand), nameof(CanBrowse),
        nameof(HasDirectory), nameof(TargetLabel))]
    private int _kindIndex;

    public LauncherKind Kind => (LauncherKind)KindIndex;
    public bool IsApp => Kind == LauncherKind.App;
    public bool IsFile => Kind == LauncherKind.File;
    public bool IsCommand => Kind == LauncherKind.Command;
    public bool CanBrowse => IsFile || Kind == LauncherKind.Folder;
    public string TargetLabel => IsCommand ? "Lệnh" : Kind == LauncherKind.Link ? "Địa chỉ" : "Đích";
    public bool HasDirectory => IsFile || IsCommand;

    partial void OnKindIndexChanged(int value)
    {
        Error = "";
        _lastAppName = null;
        Target = "";
        Arguments = "";
        WorkingDirectory = "";
        ModeIndex = 0;
    }

    public void SelectApp(InstalledApp app)
    {
        if (string.IsNullOrWhiteSpace(Name) || Name == _lastAppName)
            Name = app.Name;
        _lastAppName = app.Name;
        Target = app.AppId;
        Error = "";
    }

    private string? _lastAppName;

    public LauncherItem? Build()
    {
        string target = IsCommand ? Target : Target.Trim();
        if (CanBrowse) target = target.Trim('"');
        string directory = HasDirectory ? WorkingDirectory.Trim().Trim('"') : "";
        Error = !Enum.IsDefined(Kind) ? "Chọn loại nút."
            : string.IsNullOrWhiteSpace(target) ? IsApp ? "Chọn ứng dụng." : $"Nhập {TargetLabel.ToLowerInvariant()}."
            : IsCommand && LauncherRunner.IsUnc(directory) ? LauncherRunner.UncError
            : Kind == LauncherKind.Link && !LauncherItem.IsLink(target) ? "Cần link tuyệt đối, trừ file:"
            : CanBrowse && !Path.IsPathFullyQualified(target) ? "Nhập đường dẫn đầy đủ."
            : directory.Length > 0 && !Path.IsPathFullyQualified(directory) ? "Kiểm tra thư mục làm việc."
            : IsCommand && !Enum.IsDefined((CommandMode)ModeIndex) ? "Chọn kiểu chạy."
            : new StringInfo(Symbol.Trim()).LengthInTextElements > 2 ? "Biểu tượng tối đa 2 ký tự."
            : Group is null ? "Chọn nhóm." : "";
        if (HasError) return null;
        return new LauncherItem
        {
            Id = Source?.Id ?? Guid.NewGuid(), Kind = Kind,
            Name = string.IsNullOrWhiteSpace(Name) ? _lastAppName ?? LauncherItem.DefaultName(Kind, target) : Name.Trim(),
            Target = target, Arguments = IsFile ? Arguments : "", WorkingDirectory = directory,
            Mode = IsCommand ? (CommandMode)ModeIndex : CommandMode.KeepOpen, Symbol = Symbol.Trim()
        };
    }
}
