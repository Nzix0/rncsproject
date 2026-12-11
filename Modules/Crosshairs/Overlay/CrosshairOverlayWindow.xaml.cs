using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using RncsProject.Modules.Crosshairs.Models;
using RncsProject.Modules.Crosshairs.Services;

namespace RncsProject.Modules.Crosshairs.Overlay;

public partial class CrosshairOverlayWindow : Window
{
    private readonly DispatcherTimer _positionTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private CrosshairMonitorService.MonitorInfo? _fallbackMonitor;
    private Int32Rect? _lastPlacement;

    public CrosshairOverlayWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => MakeClickThrough();
        _positionTimer.Tick += (_, _) => RefreshPlacement();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) _positionTimer.Start();
            else _positionTimer.Stop();
        };
        Closed += (_, _) => _positionTimer.Stop();
    }

    public void ShowOnMonitor(CrosshairMonitorService.MonitorInfo monitor)
    {
        _fallbackMonitor = monitor;
        new WindowInteropHelper(this).EnsureHandle();
        RefreshPlacement(force: true);
        if (!IsVisible)
            Show();
        // WPF can supply a new rectangle when the window is shown or changes DPI.
        RefreshPlacement(force: true);
    }

    private void RefreshPlacement(bool force = false)
    {
        if (_fallbackMonitor is not { } monitor) return;
        var area = ReadForegroundClientArea() ?? new Int32Rect(monitor.Left, monitor.Top, monitor.Width, monitor.Height);
        var placement = CenterOverlay(area);
        if (!force && _lastPlacement == placement) return;
        var hwnd = new WindowInteropHelper(this).Handle;
        const uint noActivateOrZOrderChange = 0x0010 | 0x0004;
        if (!SetWindowPos(hwnd, IntPtr.Zero, placement.X, placement.Y, placement.Width, placement.Height, noActivateOrZOrderChange))
        {
            if (force) throw new Win32Exception();
            return;
        }
        _lastPlacement = placement;
        OverlayPreview.InvalidateVisual();
    }

    internal static Int32Rect CenterOverlay(Int32Rect area)
    {
        int width = Math.Min(960, area.Width);
        int height = Math.Min(960, area.Height);
        return new Int32Rect(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height);
    }

    private static Int32Rect? ReadForegroundClientArea()
    {
        var target = GetForegroundWindow();
        if (target == IntPtr.Zero || target == GetShellWindow() || IsIconic(target)) return null;
        GetWindowThreadProcessId(target, out uint processId);
        if (processId == 0 || processId == Environment.ProcessId ||
            !GetClientRect(target, out var rect) || rect.Right <= 0 || rect.Bottom <= 0)
            return null;

        var origin = new PointNative();
        if (!ClientToScreen(target, ref origin)) return null;
        // Client coordinates exclude the title bar and borders. Win32 supplies physical pixels.
        return new Int32Rect(origin.X, origin.Y, rect.Right, rect.Bottom);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RectNative { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct PointNative { public int X, Y; }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hwnd, out RectNative rect);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hwnd, ref PointNative point);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
    public void UpdateConfiguration(CrosshairConfiguration config) { OverlayPreview.Configuration = config; }
    private void MakeClickThrough()
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        int ex = GetWindowLong(hwnd, -20); SetWindowLong(hwnd, -20, ex | 0x80000 | 0x20 | 0x08000000 | 0x00000020);
    }
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint="GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr h, int n);
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint="SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr h, int n, IntPtr v);
    private static int GetWindowLong(IntPtr h,int n)=>unchecked((int)GetWindowLongPtr(h,n).ToInt64());
    private static void SetWindowLong(IntPtr h,int n,int v)=>SetWindowLongPtr(h,n,new IntPtr(v));
}
