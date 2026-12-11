using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RncsProject.Views;

/// <summary>Clips children and their effects to the inner contour of a panel.</summary>
public sealed class RoundedGrid : Grid
{
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(
        nameof(Radius), typeof(double), typeof(RoundedGrid),
        new FrameworkPropertyMetadata(12d, FrameworkPropertyMetadataOptions.AffectsArrange));

    public double Radius
    {
        get => (double)GetValue(RadiusProperty);
        set => SetValue(RadiusProperty, value);
    }

    protected override Size ArrangeOverride(Size size)
    {
        var result = base.ArrangeOverride(size);
        var bounds = new Rect(result);
        if (Clip is not RectangleGeometry geometry || geometry.Rect != bounds || geometry.RadiusX != Radius)
        {
            var clip = new RectangleGeometry(bounds, Radius, Radius);
            clip.Freeze();
            Clip = clip;
        }
        return result;
    }
}
