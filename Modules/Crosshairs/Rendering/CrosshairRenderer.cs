using System.Windows;
using System.Windows.Media;
using RncsProject.Modules.Crosshairs.Models;

namespace RncsProject.Modules.Crosshairs.Rendering;

/// <summary>Single source of drawing for the editor preview, library cards and desktop overlay.</summary>
public static class CrosshairRenderer
{
    public static void Draw(DrawingContext dc, CrosshairConfiguration config, double width, double height, double scale = 1)
    {
        ArgumentNullException.ThrowIfNull(dc);
        ArgumentNullException.ThrowIfNull(config);
        if (width <= 0 || height <= 0 || !double.IsFinite(width) || !double.IsFinite(height)) return;

        scale = double.IsFinite(scale) ? Math.Clamp(scale, .05, 8) : 1;
        scale *= config.GlobalScale / 100;
        var color = Parse(config.Color, Colors.DeepSkyBlue);
        double phase = (Environment.TickCount64 % 4500) / 4500.0;
        if (config.ColorEffect >= 2)
        {
            double Channel(int offset) => Math.Clamp(Math.Abs((phase * 6 + offset) % 6 - 3) - 1, 0, 1);
            double t = config.ColorEffect == 3 ? Math.Floor(phase * 3) / 3 : phase;
            phase = t;
            color = Color.FromRgb((byte)(255*Channel(0)), (byte)(255*Channel(4)), (byte)(255*Channel(2)));
        }
        double pulse = config.ColorEffect == 1 ? .65 + .35 * Math.Cos(phase * 2 * Math.PI) : 1;
        byte Adjust(byte channel) => (byte)Math.Clamp(Math.Round(((channel-127.5)*config.Contrast/50+127.5)*config.Brightness/100*pulse),0,255);
        color.R=Adjust(color.R); color.G=Adjust(color.G); color.B=Adjust(color.B);
        color.A = (byte)(color.A * Math.Clamp(config.Opacity, 0, 100) / 100);
        var brush = new SolidColorBrush(color);
        brush.Freeze();

        var outlineColor = Parse(config.OutlineColor, Colors.Black);
        outlineColor.A = color.A;
        var outlinePen = new Pen(new SolidColorBrush(outlineColor), Math.Max(0, config.OutlineThickness * scale));
        outlinePen.Freeze();

        var lineCap = config.Style == CrosshairStyle.Custom ? PenLineCap.Round : PenLineCap.Square;
        var pen = new Pen(brush, Math.Max(.5, config.Thickness * scale))
        {
            StartLineCap = lineCap,
            EndLineCap = lineCap
        };
        pen.Freeze();

        double size = Math.Max(1, config.Size) * scale;
        double gap = Math.Max(0, config.Gap) * scale;
        double thickness = Math.Max(.5, config.Thickness * scale);
        bool outlined = config.OutlineEnabled || config.Style == CrosshairStyle.Outlined;
        bool circularStyle = config.Style is CrosshairStyle.Circle or CrosshairStyle.CircleDot;
        bool drawDot = config.CenterDotEnabled || config.Style is CrosshairStyle.Dot or CrosshairStyle.CrossDot or CrosshairStyle.CircleDot;

        dc.PushTransform(new TranslateTransform(width / 2, height / 2));
        dc.PushTransform(new RotateTransform(Math.Clamp(config.Rotation, -360, 360)));

        bool geometryDrawn = false;
        if (config.Style is CrosshairStyle.Dot or CrosshairStyle.Minimal)
        {
            double radius = config.Style == CrosshairStyle.Minimal
                ? Math.Max(1, Math.Min(size / 2, thickness * 1.5))
                : Math.Max(1, size / 2);
            DrawDot(dc, radius, brush, outlined, outlinePen, thickness);
            geometryDrawn = true;
            drawDot = false;
        }
        else if (BuildShape(config, size, gap, thickness) is { } shape)
        {
            bool filled = config.Style == CrosshairStyle.Square;
            if (outlined && outlinePen.Thickness > 0)
                dc.DrawGeometry(null, new Pen(outlinePen.Brush,
                    (filled ? thickness : pen.Thickness) + 2 * outlinePen.Thickness), shape);
            dc.DrawGeometry(filled ? brush : null, filled ? null : pen, shape);
            geometryDrawn = true;
        }
        else if (config.Style != CrosshairStyle.Circle && config.Style != CrosshairStyle.CircleDot)
        {
            double effectiveGap = config.Style == CrosshairStyle.Open ? gap + size * .55 : gap;
            if (config.Style == CrosshairStyle.Dynamic)
                effectiveGap += size * .15 * (1 - Math.Cos(Environment.TickCount64 % 1600 / 1600.0 * 2 * Math.PI));
            var segments = BuildSegments(config, size, effectiveGap);
            if (config.Style == CrosshairStyle.X)
                segments = BuildXSegments(config, size, effectiveGap);

            if (outlined && outlinePen.Thickness > 0)
            {
                var branchOutline = new Pen(outlinePen.Brush, pen.Thickness + 2 * outlinePen.Thickness)
                {
                    StartLineCap = lineCap,
                    EndLineCap = lineCap
                };
                branchOutline.Freeze();
                foreach (var (start, end) in segments)
                    dc.DrawLine(branchOutline, start, end);
            }

            foreach (var (start, end) in segments)
                dc.DrawLine(pen, start, end);
            geometryDrawn |= segments.Count > 0;
        }

        if (circularStyle)
        {
            DrawRing(Math.Max(2, size + gap));
            geometryDrawn = true;
        }

        if (config.OuterCircleEnabled)
        {
            double radius = Math.Max(2, config.OuterCircleSize * scale);
            if (!circularStyle || Math.Abs(radius - Math.Max(2, size + gap)) > .01)
                DrawRing(radius);
            geometryDrawn = true;
        }

        if (drawDot)
        {
            var dotColor = config.Style == CrosshairStyle.CircleDot && !config.CenterDotEnabled
                ? color : Parse(config.CenterDotColor, color);
            dotColor.A = (byte)(dotColor.A * Math.Clamp(config.CenterDotOpacity, 0, 100) / 100);
            var dotBrush = new SolidColorBrush(dotColor);
            dotBrush.Freeze();
            var radius = Math.Max(1, config.CenterDotSize * scale / 2);
            DrawDot(dc, radius, dotBrush, outlined, outlinePen, thickness);
            geometryDrawn = true;
        }

        // Contradictory axis/branch switches must never silently hide the whole crosshair.
        if (!geometryDrawn)
            DrawDot(dc, Math.Max(1, thickness), brush, outlined, outlinePen, thickness);

        dc.Pop();
        dc.Pop();

        void DrawRing(double radius)
        {
            if (outlined && outlinePen.Thickness > 0)
                dc.DrawEllipse(null, new Pen(outlinePen.Brush, thickness + 2 * outlinePen.Thickness),
                    new Point(), radius, radius);
            dc.DrawEllipse(null, pen, new Point(), radius, radius);
        }
    }

    private static Geometry? BuildShape(CrosshairConfiguration config, double size, double gap, double thickness)
    {
        double radius = size * .72;
        var center = new Point();
        switch (config.Style)
        {
            case CrosshairStyle.Square:
            case CrosshairStyle.SquareOutline:
                return new RectangleGeometry(new Rect(-radius, -radius, 2 * radius, 2 * radius));
            case CrosshairStyle.Diamond:
                return Polygon(4, size);
            case CrosshairStyle.Triangle:
                return Polygon(3, size);
            case CrosshairStyle.Star:
                return Polygon(10, size, innerRatio: .42);
            case CrosshairStyle.Hexagon:
                return Polygon(6, size);
            case CrosshairStyle.Target:
                return new GeometryGroup
                {
                    Children =
                    {
                        new EllipseGeometry(center, size, size),
                        new EllipseGeometry(center, size * .54, size * .54),
                        new EllipseGeometry(center, size * .16, size * .16)
                    }
                };
            case CrosshairStyle.CircularReticle:
            case CrosshairStyle.FourDotCross:
                bool circular = config.Style == CrosshairStyle.CircularReticle;
                var group = new GeometryGroup();
                if (circular)
                    group.Children.Add(new EllipseGeometry(center, radius, radius));
                foreach (var (start, end) in BuildSegments(config, size * .42, circular ? radius + gap : gap))
                {
                    group.Children.Add(new LineGeometry(start, end));
                    if (!circular)
                    {
                        var direction = end - start;
                        direction.Normalize();
                        var dot = end + direction * (thickness * 2 + size * .18);
                        group.Children.Add(new EllipseGeometry(dot, thickness * .55, thickness * .55));
                    }
                }
                return group.Children.Count == 0 ? null : group;
            default:
                return null;
        }
    }

    private static StreamGeometry Polygon(int vertices, double radius, double innerRatio = 1)
    {
        Point Vertex(int index)
        {
            double angle = -Math.PI / 2 + 2 * Math.PI * index / vertices;
            double distance = radius * (index % 2 == 0 ? 1 : innerRatio);
            return new Point(distance * Math.Cos(angle), distance * Math.Sin(angle));
        }

        var polygon = new StreamGeometry();
        using (var context = polygon.Open())
        {
            context.BeginFigure(Vertex(0), isFilled: false, isClosed: true);
            for (int i = 1; i < vertices; i++)
                context.LineTo(Vertex(i), isStroked: true, isSmoothJoin: false);
        }
        polygon.Freeze();
        return polygon;
    }

    private static List<(Point Start, Point End)> BuildSegments(CrosshairConfiguration config, double size, double gap)
    {
        var segments = new List<(Point, Point)>(4);
        if (!config.VerticalOnly && config.LeftEnabled)
            segments.Add((new Point(-gap - size, 0), new Point(-gap, 0)));
        if (!config.VerticalOnly && config.RightEnabled)
            segments.Add((new Point(gap, 0), new Point(gap + size, 0)));
        if (!config.HorizontalOnly && config.TopEnabled)
            segments.Add((new Point(0, -gap - size), new Point(0, -gap)));
        if (!config.HorizontalOnly && config.BottomEnabled)
            segments.Add((new Point(0, gap), new Point(0, gap + size)));

        // Custom gives the branch switches full control; the other styles retain the same
        // branch options while preserving their own recognizable geometry.
        return segments;
    }

    private static List<(Point Start, Point End)> BuildXSegments(CrosshairConfiguration config, double size, double gap)
    {
        double outer = gap + size;
        var segments = new List<(Point, Point)>();
        if (config.TopEnabled && config.LeftEnabled) segments.Add((new(-outer,-outer), new(-gap,-gap)));
        if (config.BottomEnabled && config.RightEnabled) segments.Add((new(outer,outer), new(gap,gap)));
        if (config.TopEnabled && config.RightEnabled) segments.Add((new(outer,-outer), new(gap,-gap)));
        if (config.BottomEnabled && config.LeftEnabled) segments.Add((new(-outer,outer), new(-gap,gap)));
        if (config.HorizontalOnly && !config.VerticalOnly)
            segments = segments.Where((_, index) => index is 0 or 1).ToList();
        else if (config.VerticalOnly && !config.HorizontalOnly)
            segments = segments.Where((_, index) => index is 2 or 3).ToList();
        return segments;
    }

    private static void DrawDot(DrawingContext dc, double radius, Brush fill, bool outlined, Pen outline, double thickness)
    {
        if (outlined && outline.Thickness > 0)
            dc.DrawEllipse(null, outline, new Point(0, 0), radius + thickness / 2, radius + thickness / 2);
        dc.DrawEllipse(fill, null, new Point(0, 0), radius, radius);
    }

    private static Color Parse(string? value, Color fallback)
    {
        try { return (Color)ColorConverter.ConvertFromString(value ?? string.Empty)!; }
        catch (FormatException) { return fallback; }
        catch (ArgumentException) { return fallback; }
    }
}
