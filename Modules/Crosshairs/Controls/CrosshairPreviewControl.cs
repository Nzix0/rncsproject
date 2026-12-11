using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using RncsProject.Modules.Crosshairs.Models;
using RncsProject.Modules.Crosshairs.Rendering;

namespace RncsProject.Modules.Crosshairs.Controls;

public sealed class CrosshairPreviewControl : FrameworkElement
{
    private readonly System.Windows.Threading.DispatcherTimer animation = new() { Interval = TimeSpan.FromMilliseconds(50) };
    public CrosshairPreviewControl()
    {
        animation.Tick += (_, _) => InvalidateVisual();
        IsVisibleChanged += (_, _) => UpdateAnimation();
        Unloaded += (_, _) => animation.Stop();
        Loaded += (_, _) => UpdateAnimation();
    }
    private void UpdateAnimation() => animation.IsEnabled = IsLoaded && IsVisible &&
        Configuration is { } config && (config.ColorEffect > 0 || config.Style == CrosshairStyle.Dynamic);
    public static readonly DependencyProperty ConfigurationProperty = DependencyProperty.Register(nameof(Configuration), typeof(CrosshairConfiguration), typeof(CrosshairPreviewControl), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, ConfigurationChanged));
    public CrosshairConfiguration? Configuration { get => (CrosshairConfiguration?)GetValue(ConfigurationProperty); set => SetValue(ConfigurationProperty, value); }
    public bool UsePhysicalPixels { get; set; }
    private static void ConfigurationChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        var preview = (CrosshairPreviewControl)target;
        preview.UpdateAnimation();
        if (args.OldValue is CrosshairConfiguration previous)
            PropertyChangedEventManager.RemoveHandler(previous, preview.Refresh, string.Empty);
        if (args.NewValue is CrosshairConfiguration current)
            PropertyChangedEventManager.AddHandler(current, preview.Refresh, string.Empty);
    }

    private void Refresh(object? sender, System.ComponentModel.PropertyChangedEventArgs args) { UpdateAnimation(); InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc); if (Configuration is null) return;
        double scale = UsePhysicalPixels
            ? 1 / VisualTreeHelper.GetDpi(this).DpiScaleX
            : Math.Clamp(Math.Min(ActualWidth, ActualHeight) / 115, .65, 2.2);
        CrosshairRenderer.Draw(dc, Configuration, ActualWidth, ActualHeight, scale);
    }
}

