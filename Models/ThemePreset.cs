namespace MiniDashboard.Models;

public sealed record ThemePreset(string Id, string Name, bool IsDark, string BaseBg, string Surface, string Header, string SolidBg, string Accent, string Text, string Muted, string Border);

public static class ThemePresets
{
    public static IReadOnlyList<ThemePreset> All { get; } =
    [
        new("indigo", "Midnight Indigo", true, "#1E1E2E", "#2A2A3C", "#2A2A3C", "#1E1E2E", "#7C5CFC", "#E0E0E0", "#9090A0", "#3A3A4C"),
        new("catppuccin", "Catppuccin Mocha", true, "#181926", "#24273A", "#1E2030", "#181926", "#B7BDF8", "#CAD3F5", "#8087A2", "#363A4F"),
        new("nord", "Nordic Frost", true, "#1B2028", "#242B35", "#202630", "#1B2028", "#38BDF8", "#E2E8F0", "#8A99AD", "#333D4B"),
        new("matcha", "Matcha Moss", true, "#161E1B", "#1F2A26", "#1A2420", "#161E1B", "#34D399", "#E6EFEA", "#889E94", "#2D3D37"),
        new("amber", "Warm Amber Night", true, "#1F1B18", "#2B2520", "#241F1B", "#1F1B18", "#F59E0B", "#EFECE6", "#9E9589", "#3D352E"),
        new("paper", "Paper Cloud (Light)", false, "#F4F6FA", "#FFFFFF", "#E9EDF5", "#F4F6FA", "#4F46E5", "#1E293B", "#64748B", "#CBD5E1"),
        new("milk", "Warm Milk (Light)", false, "#FAF7F2", "#FFFFFF", "#F1ECE1", "#FAF7F2", "#D97706", "#292524", "#78716C", "#E6DFD3"),
        new("latte", "Latte Brown (Light)", false, "#EFE6DD", "#F8F3EE", "#E3D5C8", "#EFE6DD", "#9A5B32", "#2C1E16", "#7C685A", "#D6C4B4")
    ];

    public static ThemePreset FindOrDefault(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            foreach (var preset in All)
            {
                if (string.Equals(preset.Id, id, StringComparison.OrdinalIgnoreCase))
                    return preset;
            }
        }

        return All[0];
    }
}
