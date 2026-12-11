using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RncsProject.Modules.Resolution;

public sealed class ResolutionSurface : FrameworkElement
{
    private ResolutionProfile? _profile;
    private BitmapSource? _frame;
    private Point _cursor;
    private Point _previous;
    private Rect _placement;
    private Vector _factors = new(1, 1);
    private readonly Stopwatch _cursorClock = Stopwatch.StartNew();
    private readonly DispatcherTimer _cursorTimer;

    public ResolutionSurface()
    {
        _cursorTimer = new DispatcherTimer(DispatcherPriority.Render, Dispatcher);
        _cursorTimer.Tick += (_, _) => RedrawCursor();
        Unloaded += (_, _) => _cursorTimer.Stop();
    }

    private void RedrawCursor()
    {
        _cursorTimer.Stop();
        _cursorClock.Restart();
        InvalidateVisual();
    }

    internal event Action<Rect, Vector>? LayoutUpdatedForProfile;

    internal void Apply(ResolutionProfile profile)
    {
        if (_frame is null || _frame.PixelWidth != profile.Width || _frame.PixelHeight != profile.Height)
            _frame = RenderFrame(profile.Width, profile.Height);
        ReleaseMouseCapture();
        _cursorTimer.Stop();
        _profile = profile;
        _cursor = new(profile.Width / 2.0, profile.Height / 2.0);
        UpdatePlacement();
    }

    private static BitmapSource RenderFrame(int width, int height)
    {
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(new SolidColorBrush(Color.FromRgb(10, 28, 47)), null, new Rect(0, 0, width, height));
            var grid = new Pen(Brushes.SteelBlue, Math.Max(1, Math.Min(width, height) / 600.0));
            for (var index = 1; index < 8; index++)
            {
                double x = index * width / 8.0, y = index * height / 8.0;
                drawing.DrawLine(grid, new(x, 0), new(x, height));
                drawing.DrawLine(grid, new(0, y), new(width, y));
            }
            var radius = Math.Min(width, height) / 4.0;
            drawing.DrawEllipse(null, new Pen(Brushes.Cyan, grid.Thickness * 2),
                new(width / 2.0, height / 2.0), radius, radius);
        }
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        UpdatePlacement();
    }

    private void UpdatePlacement()
    {
        if (_profile is not { } profile || ActualWidth <= 0 || ActualHeight <= 0) return;
        _placement = ResolutionScaler.Place(profile.Width, profile.Height, ActualWidth, ActualHeight, profile.Scaling);
        _factors = MouseSensitivityEngine.Factors(profile, _placement, ActualWidth, ActualHeight);
        LayoutUpdatedForProfile?.Invoke(_placement, _factors);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        drawing.DrawRectangle(Brushes.Black, null, new Rect(RenderSize));
        if (_frame is null || _profile is not { } profile || _placement.IsEmpty) return;
        drawing.DrawImage(_frame, _placement);
        var x = _placement.X + _cursor.X / profile.Width * _placement.Width;
        var y = _placement.Y + _cursor.Y / profile.Height * _placement.Height;
        var pen = new Pen(Brushes.White, 1.5);
        drawing.DrawLine(pen, new(x - 6, y), new(x + 6, y));
        drawing.DrawLine(pen, new(x, y - 6), new(x, y + 6));
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (_profile is null || !_placement.Contains(e.GetPosition(this)) || !CaptureMouse()) return;
        _previous = e.GetPosition(this);
        e.Handled = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!IsMouseCaptured || _profile is not { } profile) return;
        var position = e.GetPosition(this);
        var delta = position - _previous;
        _previous = position;
        _cursor = new(Math.Clamp(_cursor.X + delta.X * _factors.X, 0, profile.Width),
            Math.Clamp(_cursor.Y + delta.Y * _factors.Y, 0, profile.Height));
        var remaining = TimeSpan.FromSeconds(1.0 / profile.RefreshRate) - _cursorClock.Elapsed;
        if (remaining <= TimeSpan.Zero) RedrawCursor();
        else if (!_cursorTimer.IsEnabled)
        {
            _cursorTimer.Interval = remaining;
            _cursorTimer.Start();
        }
    }
}
