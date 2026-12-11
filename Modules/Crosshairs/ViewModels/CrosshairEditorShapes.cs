using RncsProject.Modules.Crosshairs.Models;

namespace RncsProject.Modules.Crosshairs.ViewModels;

public sealed partial class CrosshairEditorViewModel
{
    internal static IReadOnlyList<ShapeOption> ShapeOptionsList { get; } =
    [
        CreateShape("Point", CrosshairStyle.Dot),
        CreateShape("Croix (+)", CrosshairStyle.Classic),
        CreateShape("Croix en X", CrosshairStyle.X),
        CreateShape("Carré", CrosshairStyle.Square),
        CreateShape("Carré avec contour", CrosshairStyle.SquareOutline),
        CreateShape("Cercle", CrosshairStyle.Circle),
        CreateShape("Cercle avec point central", CrosshairStyle.CircleDot),
        CreateShape("Losange", CrosshairStyle.Diamond),
        CreateShape("Triangle", CrosshairStyle.Triangle),
        CreateShape("Étoile", CrosshairStyle.Star),
        CreateShape("Croix avec quatre points", CrosshairStyle.FourDotCross),
        CreateShape("Réticule circulaire", CrosshairStyle.CircularReticle),
        CreateShape("Hexagone", CrosshairStyle.Hexagon),
        CreateShape("Cible", CrosshairStyle.Target)
    ];

    public IReadOnlyList<ShapeOption> ShapeOptions => ShapeOptionsList;

    public CrosshairStyle? SelectedShape
    {
        get => Style;
        set
        {
            if (value is null || value == Style) return;
            Style = value.Value;
        }
    }

    private static ShapeOption CreateShape(string label, CrosshairStyle style) =>
        new(label, new CrosshairConfiguration
        {
            Style = style,
            Size = style is CrosshairStyle.Classic or CrosshairStyle.X ? 13 : 17,
            Color = "#B8EEFF",
            Thickness = 2.5,
            Gap = style == CrosshairStyle.FourDotCross ? 3 : 0
        });

    public sealed record ShapeOption(string Label, CrosshairConfiguration Preview);
}
