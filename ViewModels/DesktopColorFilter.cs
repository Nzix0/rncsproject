using System.Runtime.InteropServices;

namespace RncsProject.ViewModels;

internal static class DesktopColorFilter
{
    private static float[]? _previous;
    private static float[]? _applied;

    internal static bool Active => _previous is not null;

    internal static bool Apply(float[] matrix)
    {
        if (!Active)
        {
            if (!Environment.Is64BitProcess || !MagInitialize()) return false;
            var previous = new float[25];
            if (!MagGetFullscreenColorEffect(previous))
            {
                MagUninitialize();
                return false;
            }
            _previous = previous;
        }
        else if (!ReadMatches(_applied!))
        {
            Release();
            return false;
        }

        if (MagSetFullscreenColorEffect(matrix))
        {
            _applied = matrix;
            if (ReadMatches(matrix)) return true;
        }

        Restore();
        return false;
    }

    internal static bool Restore()
    {
        if (_previous is not { } previous) return true;
        if (_applied is not null)
        {
            var current = new float[25];
            if (!MagGetFullscreenColorEffect(current)) return false;
            if (Matches(current, _applied) &&
                (!MagSetFullscreenColorEffect(previous) || !ReadMatches(previous))) return false;
        }
        Release();
        return true;
    }

    private static bool ReadMatches(float[] expected)
    {
        var current = new float[25];
        return MagGetFullscreenColorEffect(current) && Matches(current, expected);
    }

    private static bool Matches(float[] current, float[] expected)
    {
        for (int i = 0; i < current.Length; i++)
            if (Math.Abs(current[i] - expected[i]) > .0001f) return false;
        return true;
    }

    private static void Release()
    {
        _previous = null;
        _applied = null;
        MagUninitialize();
    }

    [DllImport("Magnification.dll")]
    private static extern bool MagInitialize();

    [DllImport("Magnification.dll")]
    private static extern bool MagUninitialize();

    [DllImport("Magnification.dll")]
    private static extern bool MagSetFullscreenColorEffect([In] float[] effect);

    [DllImport("Magnification.dll")]
    private static extern bool MagGetFullscreenColorEffect([Out] float[] effect);
}

