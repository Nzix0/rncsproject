using System.Runtime.InteropServices;
using RncsProject.Modules.Resolution;
using System.Windows.Input;
using Microsoft.Win32;
using RncsProject.Modules.Crosshairs.Models;
using RncsProject.Modules.Crosshairs.Services;
using RncsProject.Modules.Crosshairs.ViewModels;

namespace RncsProject.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private object _currentPage;
    private bool _isCrosshairMenuOpen;
    private string _activeSection = "Home";
    private string _activeCrosshairPage = "Customizer";
    private bool _isNotificationsOpen;
    private readonly CrosshairEditorViewModel _crosshairEditor;
    private readonly CrosshairLibraryViewModel _crosshairLibrary;
    private readonly FilterViewModel _filterPage = new();
    private readonly SoundViewModel _soundPage = new();
    private readonly FpsViewModel _fpsPage = new();
    private readonly MouseToolViewModel _mousePage = new();
    private readonly BarToolViewModel _barPage = new();
    private readonly ToolsViewModel _toolsPage;
    private readonly SettingsViewModel _settingsPage;
    private readonly AboutViewModel _aboutPage = new();
    private readonly OverlayPageViewModel _overlayPage;
    private readonly HomeViewModel _homePage;
    private readonly ResolutionPage _resolutionPage = new();

    public MainViewModel()
    {
        _crosshairEditor = new CrosshairEditorViewModel();
        _crosshairLibrary = new CrosshairLibraryViewModel(_crosshairEditor);
        _crosshairLibrary.NavigateToEditor += (_, _) => Navigate("Customizer");
        NavigateCommand = new RelayCommand(parameter => Navigate(parameter?.ToString()));
        _toolsPage = new ToolsViewModel(_crosshairEditor, NavigateCommand);
        _settingsPage = new SettingsViewModel(_crosshairEditor);
        _overlayPage = new OverlayPageViewModel(_crosshairEditor, NavigateCommand);
        _homePage = new HomeViewModel(NavigateCommand, _crosshairEditor);
        ToggleCrosshairMenuCommand = new RelayCommand(_ => ToggleCrosshairMenu());
        ToggleNotificationsCommand = new RelayCommand(_ =>
        {
            if (!RncsSettingsService.Current.Values.NotificationsEnabled) return;
            IsNotificationsOpen = !IsNotificationsOpen;
        });
        _currentPage = _homePage;
    }

    public ICommand NavigateCommand { get; }
    public ICommand ToggleCrosshairMenuCommand { get; }
    public ICommand ToggleNotificationsCommand { get; }
    public CrosshairEditorViewModel ShortcutEditor => _crosshairEditor;

    public void AttachWindow(System.Windows.Window window) => _crosshairEditor.AttachWindow(window);
    public void Shutdown() => _crosshairEditor.Shutdown();
    public object CurrentPage { get => _currentPage; private set { _currentPage = value; OnPropertyChanged(); } }
    public bool IsCrosshairMenuOpen { get => _isCrosshairMenuOpen; set { _isCrosshairMenuOpen = value; OnPropertyChanged(); } }
    public string ActiveSection { get => _activeSection; private set { _activeSection = value; OnPropertyChanged(); } }
    public string ActiveCrosshairPage { get => _activeCrosshairPage; private set { _activeCrosshairPage = value; OnPropertyChanged(); } }
    public bool IsNotificationsOpen { get => _isNotificationsOpen; set { _isNotificationsOpen = value; OnPropertyChanged(); } }
    public string NotificationMessage { get; } = "Aucune nouvelle notification pour le moment.";
    public string AppVersion { get; } = typeof(App).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";

    private void Navigate(string? destination)
    {
        ActiveCrosshairPage = destination switch
        {
            "Library" => "Library",
            "Customizer" or "Crosshairs" => "Customizer",
            _ => string.Empty
        };
        ActiveSection = destination switch
        {
            "Customizer" or "Library" or "Crosshairs" => "Crosshairs",
            "Display" => "Display",
            "Filter" => "Filter",
            "Sound" => "Sound",
            "FPS" => "FPS",
            "Mouse" => "Mouse",
            "Bar" => "Bar",
            "Overlay" => "Overlay",
            "Tools" => "Tools",
            "Settings" => "Settings",
            "About" => "About",
            _ => "Home"
        };
        CurrentPage = destination switch
        {
            "Home" => CreateHomePage(),
            "Crosshairs" or "Customizer" => _crosshairEditor,
            "Library" => new CrosshairLibraryPageViewModel(_crosshairLibrary),
            "Display" => _resolutionPage,
            "Filter" => _filterPage,
            "Sound" => _soundPage,
            "FPS" => _fpsPage,
            "Mouse" => _mousePage,
            "Bar" => _barPage,
            "Overlay" => _overlayPage,
            "Tools" => _toolsPage,
            "Settings" => _settingsPage,
            "About" => _aboutPage,
            _ => CreateHomePage()
        };
        IsCrosshairMenuOpen = destination is "Customizer" or "Library" or "Crosshairs";
    }

    private void ToggleCrosshairMenu()
    {
        if (!IsCrosshairMenuOpen)
        {
            IsCrosshairMenuOpen = true;
            Navigate("Crosshairs");
            return;
        }
        IsCrosshairMenuOpen = false;
    }

    private HomeViewModel CreateHomePage() => _homePage;
}

public sealed class HomeViewModel : ViewModelBase
{
    public HomeViewModel(ICommand navigateCommand, CrosshairEditorViewModel editor)
    {
        NavigateCommand = navigateCommand;
        Editor = editor;
        OpenModuleCommand = navigateCommand;
        Editor.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Editor.IsOverlayActive)) OnPropertyChanged(nameof(OverlayEnabled));
            if (e.PropertyName == nameof(Editor.SelectedMonitor)) OnPropertyChanged(nameof(Resolution));
        };
    }

    public ICommand NavigateCommand { get; }
    public ICommand OpenModuleCommand { get; }
    public CrosshairEditorViewModel Editor { get; }
    public string Resolution => Editor.SelectedMonitor is { } display ? $"{display.Width} × {display.Height}" : "Affichage";
    public bool OverlayEnabled
    {
        get => Editor.IsOverlayActive;
        set
        {
            if (value != Editor.IsOverlayActive)
                (value ? Editor.ActivateCommand : Editor.DeactivateCommand).Execute(null);
            OnPropertyChanged();
        }
    }

    public IReadOnlyList<HomeModule> Modules { get; } =
    [
        new("Filtres de couleur", "Ajuste les couleurs du bureau.", "Filter", "\uE790"),
        new("Son", "Ajuste les graves et les aigus dans l’aperçu audio.", "Sound", "\uE767"),
        new("Crosshair", "Choisis la forme, la couleur et le profil de ton viseur.", "Customizer", "\uE81D"),
        new("FPS et PC", "Explore les options de performances de ton PC.", "FPS", "\uE7F4"),
        new("Overlay en jeu", "Gère le viseur affiché par-dessus ton jeu.", "Overlay", "\uE8B9"),
        new("Résolution d’écran", "Choisis la résolution et la fréquence de ton écran.", "Display", "\uE7F4")
    ];
}

public sealed record HomeModule(string Title, string Description, string Destination, string Icon);

public sealed class CrosshairsViewModel(string title, string description)
{
    public string Title { get; } = title;
    public string Description { get; } = description;
}

public sealed class ToolsViewModel
{
    public ToolsViewModel(CrosshairEditorViewModel editor, ICommand navigateCommand)
    {
        NavigateCommand = navigateCommand;
        Editor = editor;
        var os = Environment.OSVersion.Version;
        WindowsVersion = $"Windows {(os.Build >= 22000 ? "11" : "10")} · build {os.Build}";
        Runtime = RuntimeInformation.FrameworkDescription;
        Architecture = RuntimeInformation.OSArchitecture.ToString();
        Monitors = new CrosshairMonitorService().GetMonitors().Select(x => $"{x.Name} · {x.Width} × {x.Height}{(x.IsPrimary ? " · principal" : "")}").ToArray();

    }
    public string Title { get; } = "Outils";
    public string Description { get; } = "Informations de ton système et aperçu du crosshair actuellement sélectionné.";
    public string WindowsVersion { get; }
    public string Runtime { get; }
    public string Architecture { get; }
    public IReadOnlyList<string> Monitors { get; }

    public CrosshairEditorViewModel Editor { get; }
    public ICommand NavigateCommand { get; }
    public IReadOnlyList<ToolNavigationAction> Modules { get; } =
    [
        new("◈", "Filtres de couleur", "Filtres du bureau", "Filter"),
        new("♫", "Son", "Commandes de démonstration", "Sound"),
        new("◉", "FPS", "Sélections sans application", "FPS"),
        new("⌖", "Souris", "Mesure à venir", "Mouse"),
        new("▤", "Barre", "Module en préparation", "Bar"),
        new("▧", "Overlay", "Contrôle du viseur Windows", "Overlay")
    ];
}

public sealed record ToolNavigationAction(string Icon, string Title, string Description, string Destination);

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly CrosshairEditorViewModel? _crosshairEditor;
    private readonly RncsSettings _settings = RncsSettingsService.Current.Values;
    public SettingsViewModel(CrosshairEditorViewModel? editor = null) => _crosshairEditor = editor;
    public CrosshairEditorViewModel? ShortcutEditor => _crosshairEditor;
    public bool OverlayStartsEnabled { get => _settings.OverlayStartsEnabled; set { _settings.OverlayStartsEnabled = value; Save(nameof(OverlayStartsEnabled)); } }
    public bool LaunchWithWindows { get => _settings.LaunchWithWindows; set { try { using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true); if (key is null) throw new InvalidOperationException("La clé de démarrage Windows est inaccessible."); if (value) key.SetValue("RncsProject", $"\"{Environment.ProcessPath}\""); else key.DeleteValue("RncsProject", false); _settings.LaunchWithWindows = value; Save(nameof(LaunchWithWindows)); } catch (Exception ex) { SaveStatus = $"Démarrage Windows non modifié : {ex.Message}"; OnPropertyChanged(nameof(LaunchWithWindows)); } } }
    public bool NotificationsEnabled { get => _settings.NotificationsEnabled; set { _settings.NotificationsEnabled = value; Save(nameof(NotificationsEnabled)); } }
    public string SaveStatus { get; private set; } = "Les préférences sont enregistrées dans AppData.";
    public string Title { get; } = "Paramètres";
    public string Description { get; } = "Configure le raccourci, le démarrage et le comportement de l’overlay.";
    private void Save(string property) { try { RncsSettingsService.Current.Save(); SaveStatus = "Préférence enregistrée."; } catch (Exception ex) { SaveStatus = $"Enregistrement impossible : {ex.Message}"; } OnPropertyChanged(property); OnPropertyChanged(nameof(SaveStatus)); }
}

public sealed class AboutViewModel
{
    public string Title { get; } = "À propos de RncsProject";
    public string Version { get; } = typeof(App).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";
    public string Description { get; } = "Une plateforme Windows native pensée pour les joueurs PC, conçue pour accueillir des outils et modules indépendants.";
}
