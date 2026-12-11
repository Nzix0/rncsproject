using RncsProject.Modules.Crosshairs.Models;

namespace RncsProject.Modules.Crosshairs.Services;

public sealed class CrosshairPresetService
{
    public IReadOnlyList<CrosshairConfiguration> Presets { get; } = Build();
    private static IReadOnlyList<CrosshairConfiguration> Build() => new[]
    {
        Make("Classic Cyan", CrosshairStyle.Classic, "#38BDF8", 12, 2, 5, "Classiques"),
        Make("Minimal Dot", CrosshairStyle.Dot, "#F1F5F9", 4, 2, 0, "Minimalistes", true),
        Make("Small Cross", CrosshairStyle.Classic, "#00D68F", 8, 2, 4, "Compétitifs"),
        Make("Clean White", CrosshairStyle.Open, "#F1F5F9", 12, 2, 6, "Classiques"),
        Make("Pro Green", CrosshairStyle.CrossDot, "#00D68F", 13, 2, 5, "Compétitifs"),
        Make("Circle Focus", CrosshairStyle.CircleDot, "#60CFFF", 15, 2, 6, "Cercles"),
        Make("Open Cross", CrosshairStyle.Open, "#FFFF00", 14, 2, 7, "Classiques"),
        Make("Compact Blue", CrosshairStyle.Minimal, "#168BFF", 8, 1, 3, "Minimalistes"),
        Make("Precision Red", CrosshairStyle.CrossDot, "#FF5364", 12, 2, 5, "Compétitifs"),
        Make("Thin Cross", CrosshairStyle.Outlined, "#FFFFFF", 16, 1, 8, "Classiques")
    };
    private static CrosshairConfiguration Make(string name, CrosshairStyle style, string color, double size, double thickness, double gap, string category, bool dot = false) => new() { Id = "preset-" + name.Replace(" ", "-"), Name = name, Style = style, Color = color, Size = size, Thickness = thickness, Gap = gap, Category = category, CenterDotEnabled = dot, OutlineEnabled = style == CrosshairStyle.Outlined };
}
