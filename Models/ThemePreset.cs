using System;
using System.Collections.Generic;

namespace MiniDashboard.Models;

public sealed record ThemePreset(string Id, string Name, bool IsDark, string BaseBg, string Surface, string Header, string SolidBg, string Accent, string Text, string Muted, string Border);

public static class ThemePresets
{
    public static IReadOnlyList<ThemePreset> All { get; } =
    [
        new("carbon-ice", "Carbon Ice", true, "#121416", "#202326", "#191B1E", "#121416", "#79D6FF", "#F3F6F9", "#A8B3BC", "#394149"),
        new("deep-ocean", "Deep Ocean", true, "#081829", "#112C43", "#0C2236", "#081829", "#50E2D3", "#E5F5FF", "#A0BBD1", "#294962"),
        new("pine-grove", "Pine Grove", true, "#101E19", "#20362C", "#172920", "#101E19", "#BAE879", "#EDF8EA", "#ADC3B4", "#395545"),
        new("ember-roast", "Ember Roast", true, "#241815", "#392621", "#301E19", "#241815", "#FFAB79", "#FFF0E4", "#D2B6A6", "#593F35"),
        new("plum-neon", "Plum Neon", true, "#20152A", "#352240", "#2A1C35", "#20152A", "#F6A5E0", "#F9EDFF", "#C5AFD4", "#513960"),
        new("glacier-blue", "Glacier Blue", false, "#EDF3FA", "#FFFFFF", "#DCE8F6", "#EDF3FA", "#0059AC", "#122439", "#465C73", "#B9CDE2"),
        new("jade-mist", "Jade Mist", false, "#E6F4EE", "#F8FFFC", "#D1EBE0", "#E6F4EE", "#00684F", "#102F28", "#405F55", "#ABCFC1"),
        new("honey-linen", "Honey Linen", false, "#FAF2DD", "#FFFCF4", "#F3E3BE", "#FAF2DD", "#894500", "#342819", "#67563F", "#D9C59C"),
        new("rose-clay", "Rose Clay", false, "#FBECEF", "#FFFAFB", "#F6DCE2", "#FBECEF", "#A11B4B", "#381B29", "#705060", "#E2B8C4"),
        new("iris-veil", "Iris Veil", false, "#F1EEFC", "#FDFBFF", "#E5DFFA", "#F1EEFC", "#6236B3", "#281F40", "#5E5278", "#CBBFE8")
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

