using System.Runtime.InteropServices;

namespace RncsProject.Modules.Crosshairs.Services;

public sealed class CrosshairMonitorService
{
    public sealed record MonitorInfo(string Name, int Left, int Top, int Width, int Height, bool IsPrimary)
    {
        public string DeviceName { get; init; } = "";
        public string DisplayLabel => $"{Name} • {Width} × {Height}";
        public override string ToString() => Name;
    }
    public IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var result = new List<MonitorInfo>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr handle, IntPtr dc, ref RECT rect, IntPtr data) =>
        {
            var info = new MONITORINFO { Size = Marshal.SizeOf<MONITORINFO>() };
            if (GetMonitorInfo(handle, ref info))
            {
                var bounds = info.Bounds;
                bool primary = (info.Flags & 1) != 0;
                string name = $"Écran {result.Count + 1}" + (primary ? " (principal)" : "");
                result.Add(new(name, bounds.Left, bounds.Top, bounds.Right - bounds.Left,
                    bounds.Bottom - bounds.Top, primary) { DeviceName = info.DeviceName });
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left,Top,Right,Bottom; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFO
    {
        public int Size;
        public RECT Bounds, Work;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
    }
    private delegate bool MonitorEnum(IntPtr h, IntPtr dc, ref RECT r, IntPtr data);
    [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorEnum callback, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr h, ref MONITORINFO info);
}
