using System.Windows;

namespace RncsProject.Modules.Resolution;

public enum RenderScaling { Ajuster, Remplir, Étirer }
public enum MouseCompensation { Désactivée, Automatique, Manuelle }

internal sealed record ResolutionProfile(Guid Id, string Name, int Width, int Height,
    int ReferenceWidth, int ReferenceHeight, RenderScaling Scaling, MouseCompensation Compensation,
    double FactorX, double FactorY)
{
    internal static ResolutionProfile Default => new(Guid.Empty, "", 1280, 960, 1920, 1080,
        RenderScaling.Ajuster, MouseCompensation.Automatique, 1, 1);

    public uint RefreshRate { get; init; } = 60;

    internal bool IsValid => Width is >= 1 and <= 8192 && Height is >= 1 and <= 8192 &&
        (long)Width * Height <= 33_554_432 && ReferenceWidth is >= 1 and <= 16384 &&
        ReferenceHeight is >= 1 and <= 16384 && Enum.IsDefined(Scaling) && Enum.IsDefined(Compensation) &&
        RefreshRate is >= 2 and <= 1000 && double.IsFinite(FactorX) && FactorX is >= 0.01 and <= 100 &&
        double.IsFinite(FactorY) && FactorY is >= 0.01 and <= 100;

    public override string ToString() => Name;
}

internal static class AspectRatio
{
    internal static string Label(uint width, uint height)
    {
        if (width == 0 || height == 0) return "";
        foreach (var (x, y) in new (int X, int Y)[] { (16, 9), (16, 10), (4, 3), (5, 4), (21, 9) })
        {
            if (Math.Abs(width - height * (double)x / y) < 1)
                return $"{x}:{y}";
        }

        var divisor = width;
        var remainder = height;
        while (remainder != 0) (divisor, remainder) = (remainder, divisor % remainder);
        return $"{width / divisor}:{height / divisor}";
    }
}

internal static class ResolutionScaler
{
    internal static Rect Place(double width, double height, double targetWidth, double targetHeight, RenderScaling scaling)
    {
        var x = targetWidth / width;
        var y = targetHeight / height;
        if (scaling != RenderScaling.Étirer)
            x = y = scaling == RenderScaling.Remplir ? Math.Max(x, y) : Math.Min(x, y);
        return new((targetWidth - width * x) / 2, (targetHeight - height * y) / 2, width * x, height * y);
    }
}

internal static class MouseSensitivityEngine
{
    // One reference-pixel delta should cover the same distance after both renders are fitted
    // into the same viewport. Divide the reference scale by the custom scale on each axis.
    internal static Vector Factors(ResolutionProfile profile, Rect custom, double viewportWidth, double viewportHeight)
    {
        if (profile.Compensation == MouseCompensation.Désactivée) return new(1, 1);
        if (profile.Compensation == MouseCompensation.Manuelle) return new(profile.FactorX, profile.FactorY);
        var reference = ResolutionScaler.Place(profile.ReferenceWidth, profile.ReferenceHeight,
            viewportWidth, viewportHeight, profile.Scaling);
        return new(reference.Width / profile.ReferenceWidth / (custom.Width / profile.Width),
            reference.Height / profile.ReferenceHeight / (custom.Height / profile.Height));
    }
}
