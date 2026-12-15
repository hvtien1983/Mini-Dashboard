using System.IO;

namespace MiniDashboard.Helpers;

public static class AppPaths
{
    public static string DataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MiniDashboard");

    public static string DbPath => Path.Combine(DataDir, "minidashboard.db");

    public static void EnsureDirectories() => Directory.CreateDirectory(DataDir);
}