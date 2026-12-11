using System.Runtime.InteropServices;

namespace RncsProject.Modules.Resolution;

internal static partial class WindowsDisplay
{
    internal sealed record Screen(string Id, string Name, string Adapter, string MonitorPath)
    {
        public override string ToString() => Name;
    }
    internal readonly record struct Size(uint Width, uint Height)
    {
        public override string ToString() => $"{Width} × {Height}";
    }

    private const uint Attached = 1, MirroringDriver = 8;
    internal static Screen[] Screens()
    {
        var screens = new List<Screen>();
        for (uint index = 0; ; index++)
        {
            var adapter = Device.Create();
            if (!EnumDisplayDevices(null, index, ref adapter, 0)) break;
            if ((adapter.Flags & Attached) == 0 || (adapter.Flags & MirroringDriver) != 0) continue;
            var monitor = Device.Create();
            var hasName = EnumDisplayDevices(adapter.Name, 0, ref monitor, 1); // EDD_GET_DEVICE_INTERFACE_NAME
            var label = hasName && !string.IsNullOrWhiteSpace(monitor.Description) ? monitor.Description : "Écran";
            screens.Add(new(adapter.Name, $"{label} · {adapter.Name.Replace(@"\\.\DISPLAY", "Écran ")}", adapter.Description, monitor.Id ?? string.Empty));
        }
        return screens.ToArray();
    }

    internal static Mode? Current(string id) => Read(id, -1, out var mode) ? mode : null;

    internal static Mode[] Modes(string id, Mode current)
    {
        var modes = new List<Mode>();
        for (var index = 0; Read(id, index, out var mode); index++)
        {
            if (mode.Bits == current.Bits && mode.Orientation == current.Orientation &&
                (mode.DisplayFlags & 2) == (current.DisplayFlags & 2) && mode.Hz > 1 && mode.Width > 0 && mode.Height > 0)
                modes.Add(mode);
        }
        return modes.DistinctBy(mode => (mode.Dimensions, mode.Hz)).ToArray();
    }

    private const uint DisplayFields = 0x007C0000;
    private const uint TestOnly = 2, UpdateRegistry = 1, Reset = 0x40000000;

    internal static Mode WithDimensions(Mode basis, Size size, uint rate)
    {
        basis.Fields = DisplayFields;
        basis.Width = size.Width;
        basis.Height = size.Height;
        basis.Hz = rate;
        return basis;
    }

    internal static int TestMode(string id, Mode mode) =>
        ChangeDisplaySettingsEx(id, ref mode, 0, TestOnly, 0);

    internal static int ApplyMode(string id, Mode mode, bool persist = false) =>
        ChangeDisplaySettingsEx(id, ref mode, 0, persist ? UpdateRegistry | Reset : Reset, 0);
    private static bool Read(string id, int index, out Mode mode)
    {
        mode = new Mode { StructSize = (ushort)Marshal.SizeOf<Mode>() };
        return EnumDisplaySettings(id, index, ref mode);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Device
    {
        internal uint StructSize;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Description;
        internal uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Key;
        internal static Device Create() => new() { StructSize = (uint)Marshal.SizeOf<Device>() };
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct Mode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] private string _device;
        private ushort _spec, _driver;
        internal ushort StructSize;
        private ushort _extra;
        internal uint Fields;
        private int _x, _y;
        internal uint Orientation, Output;
        private short _color, _duplex, _yResolution, _ttOption, _collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] private string _form;
        private ushort _logPixels;
        internal uint Bits, Width, Height, DisplayFlags, Hz;
        private uint _icmMethod, _icmIntent, _media, _dither, _reserved1, _reserved2, _panningWidth, _panningHeight;
        internal readonly Size Dimensions => new(Width, Height);
    }

    [DllImport("user32.dll", EntryPoint = "EnumDisplayDevicesW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayDevices(string? device, uint index, ref Device result, uint flags);

    [DllImport("user32.dll", EntryPoint = "EnumDisplaySettingsW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettings(string device, int index, ref Mode result);


    [DllImport("user32.dll", EntryPoint = "ChangeDisplaySettingsExW", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettingsEx(string device, ref Mode mode, nint hwnd, uint flags, nint parameter);
}
