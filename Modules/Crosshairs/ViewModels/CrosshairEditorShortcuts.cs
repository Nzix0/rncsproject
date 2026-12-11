using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using RncsProject.Modules.Crosshairs.Services;
using RncsProject.ViewModels;

namespace RncsProject.Modules.Crosshairs.ViewModels;

public sealed partial class CrosshairEditorViewModel
{
    private const string OverlayAction = "Overlay";
    private const string CapturePrompt = "Appuyez sur une touche...";
    private static readonly (string Id, string Label, string Default)[] ShortcutActions =
    [
        (OverlayAction, "Afficher / masquer le réticule", "F1"),
        ("Profile", "Changer de profil", "F2"),
        ("Reset", "Réinitialiser les réglages", "F3"),
        ("Grow", "Augmenter la taille", "Up"),
        ("Shrink", "Diminuer la taille", "Down")
    ];
    private Window? _shortcutWindow;
    private string? _captureAction;
    private bool _restoringShortcut;
    private Key? _capturedKeyAwaitingRelease;
    private string _shortcutStatus = "";

    public ICommand CaptureShortcutCommand { get; private set; } = null!;
    public string BindText => _captureAction == OverlayAction ? CapturePrompt : $"Bind : {SelectedHotkey}";
    public string ShortcutStatus
    {
        get => _shortcutStatus;
        private set { _shortcutStatus = value; OnPropertyChanged(); }
    }
    public string SelectedHotkey => GetShortcut(OverlayAction)?.ToString() ?? "Non attribué";
    public string OverlayKey => ShortcutText(OverlayAction);
    public string ProfileKey => ShortcutText("Profile");
    public string ResetKey => ShortcutText("Reset");
    public string GrowKey => ShortcutText("Grow");
    public string ShrinkKey => ShortcutText("Shrink");

    private string ShortcutText(string action) =>
        _captureAction == action ? CapturePrompt : GetShortcut(action)?.ToString() ?? "Non attribué";

    private static ShortcutGesture? GetShortcut(string action)
    {
        var settings = RncsSettingsService.Current.Values;
        return ShortcutGesture.Parse(action == OverlayAction ? settings.Hotkey
            : settings.EditorKeys.GetValueOrDefault(action, ShortcutActions.First(item => item.Id == action).Default));
    }

    private void InitializeShortcuts() => CaptureShortcutCommand = new RelayCommand(parameter =>
    {
        if (parameter is not string action || !ShortcutActions.Any(item => item.Id == action)) return;
        _captureAction = _captureAction == action ? null : action;
        ShortcutStatus = _captureAction is null ? "Modification annulée." : "Échap pour annuler.";
        NotifyShortcuts();
    });

    internal void CancelShortcutCapture()
    {
        if (_captureAction is null) return;
        _captureAction = null;
        ShortcutStatus = "Modification annulée.";
        NotifyShortcuts();
    }

    private void NotifyShortcuts()
    {
        foreach (var action in ShortcutActions) OnPropertyChanged(action.Id + "Key");
        OnPropertyChanged(nameof(SelectedHotkey));
        OnPropertyChanged(nameof(BindText));
    }

    private static bool TextEntryFocused => Keyboard.FocusedElement is TextBoxBase or PasswordBox
        or ComboBox { IsEditable: true };

    private void AttachShortcuts(Window window)
    {
        _shortcutWindow = window;
        window.PreviewKeyDown += CaptureKeyDown;
        window.PreviewKeyUp += ReleaseCapturedKey;
        window.KeyDown += RunLocalShortcut;
        window.GotKeyboardFocus += ShortcutFocusChanged;
        window.LostKeyboardFocus += ShortcutFocusChanged;
        window.Activated += ShortcutFocusChanged;
        window.Deactivated += ShortcutDeactivated;
        _hotkey = new CrosshairHotkeyService(window);
        _hotkey.Pressed += GlobalShortcutPressed;
        SyncGlobalShortcut();
    }

    private void DetachShortcuts()
    {
        if (_shortcutWindow is not { } window) return;
        window.PreviewKeyDown -= CaptureKeyDown;
        window.PreviewKeyUp -= ReleaseCapturedKey;
        window.KeyDown -= RunLocalShortcut;
        window.GotKeyboardFocus -= ShortcutFocusChanged;
        window.LostKeyboardFocus -= ShortcutFocusChanged;
        window.Activated -= ShortcutFocusChanged;
        window.Deactivated -= ShortcutDeactivated;
        _shortcutWindow = null;
        _hotkey?.Dispose();
        _hotkey = null;
    }

    private void ShortcutFocusChanged(object? sender, EventArgs e) =>
        _shortcutWindow?.Dispatcher.BeginInvoke(() =>
        {
            if (_shortcutWindow?.IsActive == true && TextEntryFocused) CancelShortcutCapture();
            SyncGlobalShortcut();
        });

    private void ShortcutDeactivated(object? sender, EventArgs e)
    {
        CancelShortcutCapture();
        SyncGlobalShortcut();
    }

    private void SyncGlobalShortcut()
    {
        if (_hotkey is null || _restoringShortcut) return;
        if ((_shortcutWindow?.IsActive == true && TextEntryFocused) || GetShortcut(OverlayAction) is not { } gesture)
            _hotkey.Unregister();
        else if (!RegisterGlobal(gesture))
            ShortcutStatus = $"{gesture} est réservé par Windows ou utilisé par une autre application.";
    }

    private bool RegisterGlobal(ShortcutGesture gesture) =>
        gesture.Key != Key.F12 && (_hotkey?.Register(KeyInterop.VirtualKeyFromKey(gesture.Key), gesture.WindowsModifiers) ?? false);

    private void GlobalShortcutPressed(object? sender, EventArgs e)
    {
        if (_restoringShortcut || (_shortcutWindow?.IsActive == true && TextEntryFocused)) return;
        if (_capturedKeyAwaitingRelease is { } captured && captured == GetShortcut(OverlayAction)?.Key)
        {
            if (Keyboard.IsKeyDown(captured)) return;
            _capturedKeyAwaitingRelease = null;
        }
        if (_captureAction is not null && GetShortcut(OverlayAction) is { } gesture)
            AssignCapturedShortcut(gesture);
        else SetOverlay(!IsOverlayActive);
    }

    private void CaptureKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (_capturedKeyAwaitingRelease == key)
        {
            if (e.IsRepeat) { e.Handled = true; return; }
            _capturedKeyAwaitingRelease = null;
        }
        if (_captureAction is null || TextEntryFocused) return;
        e.Handled = true;
        if (e.IsRepeat) return;
        if (e.Key == Key.Escape) CancelShortcutCapture();
        else if (ShortcutGesture.FromEvent(e) is { } gesture)
        {
            AssignCapturedShortcut(gesture);
            if (Keyboard.IsKeyDown(gesture.Key)) _capturedKeyAwaitingRelease = gesture.Key;
        }
    }

    private void ReleaseCapturedKey(object sender, KeyEventArgs e)
    {
        if (_capturedKeyAwaitingRelease == (e.Key == Key.System ? e.SystemKey : e.Key))
            _capturedKeyAwaitingRelease = null;
    }

    private void AssignCapturedShortcut(ShortcutGesture gesture)
    {
        if (_captureAction is not { } action) return;
        _captureAction = null;
        _restoringShortcut = true;
        NotifyShortcuts();
        try { AssignShortcut(action, gesture); }
        finally { _restoringShortcut = false; SyncGlobalShortcut(); }
    }

    private void AssignShortcut(string action, ShortcutGesture gesture)
    {
        var conflicts = ShortcutActions.Where(item => item.Id != action && GetShortcut(item.Id) == gesture).ToArray();
        if (conflicts.Length > 0)
        {
            var names = string.Join(", ", conflicts.Select(item => item.Label));
            if (MessageBox.Show(_shortcutWindow!, $"{gesture} est déjà utilisé par « {names} ». Veux-tu remplacer cette attribution ?",
                    "Conflit de raccourcis", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                ShortcutStatus = "Modification annulée.";
                return;
            }
        }

        var settings = RncsSettingsService.Current.Values;
        var previousGlobal = settings.Hotkey;
        var previousLocal = new Dictionary<string, string>(settings.EditorKeys);
        if (action == OverlayAction && !RegisterGlobal(gesture))
        {
            ShortcutStatus = gesture.Key == Key.F12 ? "F12 est réservé par Windows pour les raccourcis globaux."
                : $"{gesture} est réservé par Windows ou utilisé par une autre application.";
            MessageBox.Show(_shortcutWindow!, ShortcutStatus, "Raccourci global indisponible", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        foreach (var conflict in conflicts)
        {
            if (conflict.Id == OverlayAction) settings.Hotkey = "";
            else settings.EditorKeys[conflict.Id] = "";
        }
        if (action == OverlayAction) settings.Hotkey = gesture.StorageValue;
        else settings.EditorKeys[action] = gesture.StorageValue;

        try
        {
            RncsSettingsService.Current.Save();
            ShortcutStatus = $"Raccourci {gesture} enregistré.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            settings.Hotkey = previousGlobal;
            settings.EditorKeys = previousLocal;
            if (GetShortcut(OverlayAction) is { } previous && !RegisterGlobal(previous)) _hotkey?.Unregister();
            ShortcutStatus = "Impossible d’enregistrer le raccourci. Les réglages précédents sont conservés.";
            MessageBox.Show(_shortcutWindow!, ShortcutStatus, "Raccourcis", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        NotifyShortcuts();
    }

    private void RunLocalShortcut(object sender, KeyEventArgs e)
    {
        if (_captureAction is not null || e.Handled || TextEntryFocused ||
            Keyboard.FocusedElement is RangeBase or ComboBox || ShortcutGesture.FromEvent(e) is not { } gesture) return;

        if (gesture == GetShortcut("Profile"))
        {
            if (!e.IsRepeat && SavedCrosshairs.Count > 0)
            {
                var current = SavedCrosshairs.FirstOrDefault(profile => profile.Id == Configuration.Id);
                LoadForEditing(SavedCrosshairs[(SavedCrosshairs.IndexOf(current!) + 1) % SavedCrosshairs.Count]);
            }
        }
        else if (gesture == GetShortcut("Reset")) { if (!e.IsRepeat) ResetCommand.Execute(null); }
        else if (gesture == GetShortcut("Grow")) Size = Math.Min(100, Size + 1);
        else if (gesture == GetShortcut("Shrink")) Size = Math.Max(1, Size - 1);
        else return;
        e.Handled = true;
    }
}
