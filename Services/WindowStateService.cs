using System.IO;
using System.Text.Json;
using MiniDashboard.Helpers;

namespace MiniDashboard.Services;

public class WindowStateService
{
    private readonly string _path = AppPaths.SettingsPath;

    public record State(double Left, double Top, double Width, double Height, bool Topmost);

    public State Load()
    {
        try
        {
            if (File.Exists(_path))
                return JsonSerializer.Deserialize<State>(File.ReadAllText(_path))!;
        }
        catch { }
        return new State(100, 100, 360, 540, false);
    }

    public void Save(State s)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(s));
    }
}