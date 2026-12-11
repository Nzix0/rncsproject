using System.Windows.Input;

namespace RncsProject.Modules.Crosshairs.Services;

internal readonly record struct ShortcutGesture(Key Key, ModifierKeys Modifiers)
{
    internal uint WindowsModifiers =>
        (Modifiers.HasFlag(ModifierKeys.Alt) ? 1u : 0) |
        (Modifiers.HasFlag(ModifierKeys.Control) ? 2u : 0) |
        (Modifiers.HasFlag(ModifierKeys.Shift) ? 4u : 0);

    internal static ShortcutGesture? FromEvent(KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        return IsSupported(key, Keyboard.Modifiers) ? new(key, Keyboard.Modifiers) : null;
    }

    internal static ShortcutGesture? Parse(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return null;
        var parts = stored.Split('+', StringSplitOptions.TrimEntries);
        var modifiers = ModifierKeys.None;
        foreach (var part in parts.SkipLast(1))
        {
            var modifier = part.ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" => ModifierKeys.Control,
                "ALT" => ModifierKeys.Alt,
                "SHIFT" => ModifierKeys.Shift,
                _ => ModifierKeys.None
            };
            if (modifier == ModifierKeys.None || modifiers.HasFlag(modifier)) return null;
            modifiers |= modifier;
        }

        var token = parts[^1];
        var key = token switch
        {
            "↑" => Key.Up, "↓" => Key.Down, "←" => Key.Left, "→" => Key.Right,
            _ => Enum.TryParse<Key>(token.Length == 1 && char.IsAsciiDigit(token[0]) ? $"D{token}" : token, true, out var parsed)
                ? parsed : Key.None
        };
        return IsSupported(key, modifiers) ? new(key, modifiers) : null;
    }

    private static bool IsSupported(Key key, ModifierKeys modifiers) =>
        (modifiers & ~(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift)) == 0 &&
        key is not (Key.None or Key.Escape or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.System
            or Key.DeadCharProcessed or Key.ImeProcessed) &&
        Enum.IsDefined(key) && KeyInterop.VirtualKeyFromKey(key) != 0;

    private string Prefix => $"{(Modifiers.HasFlag(ModifierKeys.Control) ? "Ctrl + " : "")}{(Modifiers.HasFlag(ModifierKeys.Alt) ? "Alt + " : "")}{(Modifiers.HasFlag(ModifierKeys.Shift) ? "Shift + " : "")}";

    internal string StorageValue => Prefix + Key;

    public override string ToString() => Prefix + (Key switch
    {
        >= Key.D0 and <= Key.D9 => ((int)Key - (int)Key.D0).ToString(),
        >= Key.NumPad0 and <= Key.NumPad9 => $"Pavé {(int)Key - (int)Key.NumPad0}",
        Key.Up => "↑", Key.Down => "↓", Key.Left => "←", Key.Right => "→",
        Key.Space => "Espace", Key.Return => "Entrée", Key.Back => "Retour arrière",
        Key.Delete => "Suppr", Key.Insert => "Inser", Key.Home => "Début", Key.End => "Fin",
        Key.PageUp => "Page ↑", Key.PageDown => "Page ↓",
        Key.Add => "Pavé +", Key.Subtract => "Pavé −", Key.Multiply => "Pavé ×",
        Key.Divide => "Pavé ÷", Key.Decimal => "Pavé décimal",
        _ => Key.ToString()
    });
}
