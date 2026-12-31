using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text.Json.Serialization;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MiniDashboard.Widgets.Launcher;

[JsonConverter(typeof(JsonStringEnumConverter<LauncherKind>))]
public enum LauncherKind { App, File, Folder, Link, Command }

[JsonConverter(typeof(JsonStringEnumConverter<CommandMode>))]
public enum CommandMode { KeepOpen, Close, Hidden }

public sealed record InstalledApp(string Name, string AppId)
{
    // Trình đọc màn hình lấy tên dòng trong danh sách từ ToString.
    public override string ToString() => Name;
}

public sealed record Shortcut(string Target, string Arguments, string WorkingDirectory);

public sealed partial class LauncherGroup : ObservableObject
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label), nameof(Named))]
    private string _name = "";

    [JsonIgnore] public string Label => Name.Length == 0 ? "Không tên" : Name;
    [JsonIgnore] public bool Named => Name.Length != 0;
    public ObservableCollection<LauncherItem> Items { get; } = [];

    public override string ToString() => Label;
}

public sealed class LauncherItem : ObservableObject
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [JsonRequired] public LauncherKind Kind { get; init; }
    public string Name { get; set; } = "";
    public string Target { get; init; } = "";
    public string Arguments { get; init; } = "";
    public string WorkingDirectory { get; init; } = "";
    public CommandMode Mode { get; init; }
    public string Symbol { get; init; } = "";

    [JsonIgnore] public bool CanLocate => Kind is LauncherKind.File or LauncherKind.Folder;
    [JsonIgnore] public string Glyph => Symbol.Length > 0 ? Symbol : Kind == LauncherKind.Command
        ? "›_" : Name.Length == 0 ? "?" : StringInfo.GetNextTextElement(Name).ToUpperInvariant();

    private BitmapSource? _icon;
    [JsonIgnore]
    public BitmapSource? Icon
    {
        get => _icon;
        internal set => SetProperty(ref _icon, value);
    }

    public static bool IsLink(string target)
        => Uri.TryCreate(target, UriKind.Absolute, out var uri) && !uri.IsFile;

    public static string DefaultName(LauncherKind kind, string target)
    {
        if (kind == LauncherKind.Link && Uri.TryCreate(target, UriKind.Absolute, out var uri))
            return uri.Host.Length > 0 ? uri.Host : uri.Scheme;
        var name = kind switch
        {
            LauncherKind.File => Path.GetFileNameWithoutExtension(target),
            LauncherKind.Folder => Path.GetFileName(Path.TrimEndingDirectorySeparator(target)),
            _ => target
        };
        return string.IsNullOrWhiteSpace(name) ? target : name;
    }

    public override string ToString() => Name;

    public bool SameAction(LauncherItem other) => Kind == other.Kind && Arguments == other.Arguments
        && string.Equals(Target, other.Target, CanLocate ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
