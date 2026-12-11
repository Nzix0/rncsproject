using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace RncsProject.Modules.Crosshairs.Services;

public sealed class CrosshairHotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312; private const uint ModNoRepeat = 0x4000;
    private readonly HwndSource _source;
    private int _id = 0x524E;
    private (int Key, uint Modifiers)? _registration;
    public event EventHandler? Pressed;
    public CrosshairHotkeyService(Window window)
    {
        var helper = new WindowInteropHelper(window); helper.EnsureHandle(); _source = HwndSource.FromHwnd(helper.Handle)!; _source.AddHook(Hook);
    }
    public bool Register(int virtualKey = 0x75, uint modifiers = 0)
    {
        if (_registration == (virtualKey, modifiers)) return true;
        int nextId = _id == 0x524E ? 0x524F : 0x524E;
        if (!RegisterHotKey(_source.Handle, nextId, modifiers | ModNoRepeat, (uint)virtualKey)) return false;
        Unregister(); _id = nextId; _registration = (virtualKey, modifiers); return true;
    }
    public void Unregister()
    {
        if (_registration is null) return;
        UnregisterHotKey(_source.Handle, _id);
        _registration = null;
    }
    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp, ref bool handled) { if (msg == WmHotkey && _registration.HasValue && wp.ToInt32() == _id) { Pressed?.Invoke(this, EventArgs.Empty); handled = true; } return IntPtr.Zero; }
    public void Dispose() { Unregister(); _source.RemoveHook(Hook); }
    [DllImport("user32.dll", SetLastError = true)] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
