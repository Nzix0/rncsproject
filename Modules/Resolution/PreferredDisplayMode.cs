using System.Runtime.InteropServices;

namespace RncsProject.Modules.Resolution;

internal static partial class WindowsDisplay
{
    internal static (Size? Preferred, Size? Signal) ReadOutput(string sourceName)
    {
        const uint activePaths = 2;
        const int insufficientBuffer = 122;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (GetDisplayConfigBufferSizes(activePaths, out var paths, out var modes) != 0) return default;
            var pathInfo = new DisplayPath[paths];
            var modeInfo = new DisplayModeInfo[modes];
            var result = QueryDisplayConfig(activePaths, ref paths, pathInfo, ref modes, modeInfo, 0);
            if (result == insufficientBuffer) continue; // Topology changed since sizing.
            if (result != 0) return default;

            var matching = pathInfo.Take((int)paths).Where(path =>
            {
                var source = new SourceName
                {
                    Header = DeviceInfoHeader.Create<SourceName>(1, path.SourceAdapter, path.SourceId)
                };
                return DisplayConfigGetSourceName(ref source) == 0 &&
                    string.Equals(source.Name, sourceName, StringComparison.OrdinalIgnoreCase);
            }).ToArray();
            if (matching.Length != 1) return default; // Cloned outputs can have different preferred timings.

            var path = matching[0];
            var preferred = new PreferredMode
            {
                Header = DeviceInfoHeader.Create<PreferredMode>(3, path.TargetAdapter, path.TargetId)
            };
            Size? signal = path.TargetModeIndex < modes && modeInfo[path.TargetModeIndex] is { Type: 2, ActiveWidth: > 0, ActiveHeight: > 0 } active
                ? new(active.ActiveWidth, active.ActiveHeight) : null;
            if (DisplayConfigGetPreferredMode(ref preferred) != 0 || preferred.Width == 0 || preferred.Height == 0)
                return (null, signal);

            return (path.Rotation is 2 or 4 ? new(preferred.Height, preferred.Width) : new(preferred.Width, preferred.Height), signal);
        }
        return default;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterId { internal uint Low; internal int High; }

    [StructLayout(LayoutKind.Sequential)]
    private struct DeviceInfoHeader
    {
        internal uint Type, Size;
        internal AdapterId Adapter;
        internal uint Id;
        internal static DeviceInfoHeader Create<T>(uint type, AdapterId adapter, uint id) =>
            new() { Type = type, Size = (uint)Marshal.SizeOf<T>(), Adapter = adapter, Id = id };
    }

    // Only the fields used for locating the physical output are needed here.
    [StructLayout(LayoutKind.Explicit, Size = 72)]
    private struct DisplayPath
    {
        [FieldOffset(0)] internal AdapterId SourceAdapter;
        [FieldOffset(8)] internal uint SourceId;
        [FieldOffset(20)] internal AdapterId TargetAdapter;
        [FieldOffset(28)] internal uint TargetId;
        [FieldOffset(32)] internal uint TargetModeIndex;
        [FieldOffset(40)] internal uint Rotation;
    }

    [StructLayout(LayoutKind.Explicit, Size = 64)]
    private struct DisplayModeInfo
    {
        [FieldOffset(0)] internal uint Type;
        [FieldOffset(40)] internal uint ActiveWidth;
        [FieldOffset(44)] internal uint ActiveHeight;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SourceName
    {
        internal DeviceInfoHeader Header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string Name;
    }

    [StructLayout(LayoutKind.Explicit, Size = 80)]
    private struct PreferredMode
    {
        [FieldOffset(0)] internal DeviceInfoHeader Header;
        [FieldOffset(20)] internal uint Width;
        [FieldOffset(24)] internal uint Height;
        [FieldOffset(32)] private ulong _targetModeAlignment;
    }

    [DllImport("user32.dll")]
    private static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);

    [DllImport("user32.dll")]
    private static extern int QueryDisplayConfig(uint flags, ref uint paths, [Out] DisplayPath[] pathInfo,
        ref uint modes, [Out] DisplayModeInfo[] modeInfo, nint topology);

    [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")]
    private static extern int DisplayConfigGetSourceName(ref SourceName source);

    [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")]
    private static extern int DisplayConfigGetPreferredMode(ref PreferredMode preferred);
}
