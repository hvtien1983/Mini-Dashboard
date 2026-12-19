using System.IO;

namespace MiniDashboard.Helpers;

public static class AppPaths
{
#if DEBUG
    private const string AppFolder = "MiniDashboard-Dev";
#else
    private const string AppFolder = "MiniDashboard";
#endif

    public static string DataDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        AppFolder);

    public static string RoamingDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        AppFolder);

    public static string DbPath => Path.Combine(DataDir, "minidashboard.db");

    public static string SettingsPath => Path.Combine(RoamingDir, "settings.json");

    public static string GmailTokenDir => Path.Combine(DataDir, "gmail-token");

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(DataDir);
        Directory.CreateDirectory(RoamingDir);
    }
}