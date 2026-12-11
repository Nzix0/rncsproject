using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using MediaColor = System.Windows.Media.Color;
using MediaColorConverter = System.Windows.Media.ColorConverter;
using MediaColors = System.Windows.Media.Colors;
using Microsoft.Win32;
using RncsProject.Modules.Crosshairs.Models;
using RncsProject.Modules.Crosshairs.Overlay;
using RncsProject.Modules.Crosshairs.Services;
using RncsProject.ViewModels;

namespace RncsProject.Modules.Crosshairs.ViewModels;

public sealed partial class CrosshairEditorViewModel : ViewModelBase
{
    private readonly CrosshairStorageService _storage;
    private CrosshairConfiguration _configuration = new();
    private CrosshairOverlayWindow? _overlay;
    private CrosshairHotkeyService? _hotkey;
    private string _status = "Modifie les réglages : l’aperçu se met à jour immédiatement.";
    private bool _isOverlayActive;
    private bool _previewLight;
    private bool _previewGame = true;
    private double _previewZoom = 1;
    public CrosshairEditorViewModel()
    {
        var preferences = RncsSettingsService.Current.Values;
        _storage = new CrosshairStorageService(string.IsNullOrWhiteSpace(preferences.CrosshairFolder) ? null : preferences.CrosshairFolder);
        InitializeShortcuts();
        SavedCrosshairs = _storage.LoadAll(); Presets = new CrosshairPresetService().Presets;
        foreach (var preset in Presets) preset.IsFavorite = SavedCrosshairs.FirstOrDefault(x => x.Id == preset.Id)?.IsFavorite == true;
        if (_storage.LoadWarnings.Count > 0) _status = $"{_storage.LoadWarnings.Count} fichier(s) de viseur ignoré(s). Consulte le dossier Crosshairs de tes données utilisateur.";
        Styles = Enum.GetValues<CrosshairStyle>(); Palette = ["#FFFFFF", "#FF0000", "#FFA500", "#FFFF00", "#00D63C", "#00DFFF", "#901AFF", "#FF69B4"];
        Monitors = new CrosshairMonitorService().GetMonitors();
        _selectedMonitor = FindPreferredMonitor();
        SaveCommand = new RelayCommand(_ => Save()); ResetCommand = new RelayCommand(_ => Configuration = new());
        ActivateCommand = new RelayCommand(_ => SetOverlay(true)); DeactivateCommand = new RelayCommand(_ => SetOverlay(false));
        LoadCommand = new RelayCommand(x => { if (x is CrosshairConfiguration c) LoadForEditing(c); });
        DeleteCommand = new RelayCommand(x => { if (x is CrosshairConfiguration c) Delete(c); });
        DuplicateCommand = new RelayCommand(x => { if (x is CrosshairConfiguration c) Duplicate(c); });
        ImportCommand = new RelayCommand(_ => Import()); ExportCommand = new RelayCommand(_ => Export());
        ColorCommand = new RelayCommand(x => { if (x is string color) Color = color; });
        StyleCommand = new RelayCommand(x => { if (x is CrosshairStyle style) Style = style; });
        ToggleFavoriteCommand = new RelayCommand(x => { if (x is CrosshairConfiguration c) ToggleFavorite(c); });
    }
    public CrosshairConfiguration Configuration { get=>_configuration; set { _configuration=value; OnPropertyChanged(); NotifyConfig(); } }
    internal void LoadForEditing(CrosshairConfiguration source)
    {
        var copy = source.Clone();
        if (Presets.Any(preset => preset.Id == source.Id))
            copy.Id = Guid.NewGuid().ToString("N");
        Configuration = copy;
    }
    public string Name { get=>Configuration.Name; set { Configuration.Name=value; NotifyConfig(); } }
    public CrosshairStyle Style { get=>Configuration.Style; set { Configuration.Style=value; NotifyConfig(); } }
    public string Color { get=>Configuration.Color; set { Configuration.Color=value; NotifyConfig(); } }
    public double GlobalScale { get => Configuration.GlobalScale; set { Configuration.GlobalScale=value; NotifyConfig(); } }
    public double Size { get=>Configuration.Size; set { Configuration.Size=value; NotifyConfig(); } }
    public double Thickness { get=>Configuration.Thickness; set { Configuration.Thickness=value; NotifyConfig(); } }
    public double Gap { get=>Configuration.Gap; set { Configuration.Gap=value; NotifyConfig(); } }
    public double Opacity { get=>Configuration.Opacity; set { Configuration.Opacity=value; NotifyConfig(); } }
    public bool OutlineEnabled { get=>Configuration.OutlineEnabled; set { Configuration.OutlineEnabled=value; NotifyConfig(); } }
    public string OutlineColor { get=>Configuration.OutlineColor; set { Configuration.OutlineColor=value; NotifyConfig(); } }
    public double OutlineThickness { get=>Configuration.OutlineThickness; set { Configuration.OutlineThickness=value; NotifyConfig(); } }
    public bool CenterDotEnabled { get=>Configuration.CenterDotEnabled; set { Configuration.CenterDotEnabled=value; NotifyConfig(); } }
    public double CenterDotSize { get=>Configuration.CenterDotSize; set { Configuration.CenterDotSize=value; NotifyConfig(); } }
    public string CenterDotColor { get=>Configuration.CenterDotColor; set { Configuration.CenterDotColor=value; NotifyConfig(); } }
    public double CenterDotOpacity { get=>Configuration.CenterDotOpacity; set { Configuration.CenterDotOpacity=value; NotifyConfig(); } }
    public double Rotation { get=>Configuration.Rotation; set { Configuration.Rotation=value; NotifyConfig(); } }
    public bool OuterCircleEnabled { get=>Configuration.OuterCircleEnabled; set { Configuration.OuterCircleEnabled=value; NotifyConfig(); } }
    public double OuterCircleSize { get=>Configuration.OuterCircleSize; set { Configuration.OuterCircleSize=value; NotifyConfig(); } }
    public bool HorizontalOnly { get=>Configuration.HorizontalOnly; set { Configuration.HorizontalOnly=value; NotifyConfig(); } }
    public bool VerticalOnly { get=>Configuration.VerticalOnly; set { Configuration.VerticalOnly=value; NotifyConfig(); } }
    public bool TopEnabled { get=>Configuration.TopEnabled; set { Configuration.TopEnabled=value; NotifyConfig(); } }
    public bool BottomEnabled { get=>Configuration.BottomEnabled; set { Configuration.BottomEnabled=value; NotifyConfig(); } }
    public bool LeftEnabled { get=>Configuration.LeftEnabled; set { Configuration.LeftEnabled=value; NotifyConfig(); } }
    public bool RightEnabled { get=>Configuration.RightEnabled; set { Configuration.RightEnabled=value; NotifyConfig(); } }
    public bool IsFavorite { get=>Configuration.IsFavorite; set { Configuration.IsFavorite=value; NotifyConfig(); } }
    public IReadOnlyList<CrosshairStyle> Styles { get; }
    public IReadOnlyList<CrosshairMonitorService.MonitorInfo> Monitors { get; private set; }
    private CrosshairMonitorService.MonitorInfo? _selectedMonitor;
    public CrosshairMonitorService.MonitorInfo? SelectedMonitor
    {
        get => _selectedMonitor;
        set
        {
            if (value is null || !Monitors.Contains(value)) return;
            _selectedMonitor = value;
            OnPropertyChanged();
            var preferences = RncsSettingsService.Current.Values;
            preferences.MonitorName = value.Name;
            preferences.MonitorDeviceName = value.DeviceName;
            if (IsOverlayActive) SetOverlay(true);
            SavePreferences();
        }
    }

    private CrosshairMonitorService.MonitorInfo? FindPreferredMonitor()
    {
        var preferences = RncsSettingsService.Current.Values;
        var preferred = string.IsNullOrEmpty(preferences.MonitorDeviceName)
            ? Monitors.FirstOrDefault(monitor => monitor.Name == preferences.MonitorName)
            : Monitors.FirstOrDefault(monitor => monitor.DeviceName == preferences.MonitorDeviceName);
        return preferred ?? Monitors.FirstOrDefault(monitor => monitor.IsPrimary) ?? Monitors.FirstOrDefault();
    }
    public int Red { get => ParseColor().R; set => SetRgb(value, ParseColor().G, ParseColor().B); }
    public int Green { get => ParseColor().G; set => SetRgb(ParseColor().R, value, ParseColor().B); }
    public int Blue { get => ParseColor().B; set => SetRgb(ParseColor().R, ParseColor().G, value); }
    public double Hue { get => GetHue(); set => SetHue(value); }
    public IReadOnlyList<string> Palette { get; }
    public IReadOnlyList<CrosshairConfiguration> Presets { get; }
    public ObservableCollection<CrosshairConfiguration> SavedCrosshairs { get; }
    public IEnumerable<CrosshairConfiguration> Favorites => Presets.Concat(SavedCrosshairs.Where(saved => Presets.All(preset => preset.Id != saved.Id))).Where(x=>x.IsFavorite);
    public string Status { get=>_status; private set { _status=value; OnPropertyChanged(); } }
    public IReadOnlyList<CrosshairConfiguration> AllPresets => Presets;
    public bool IsOverlayActive { get=>_isOverlayActive; private set { _isOverlayActive=value; OnPropertyChanged(); } }
    public bool PreviewLight { get=>_previewLight; set { if (_previewLight == value) return; _previewLight=value; if (value) PreviewGame=false; OnPropertyChanged(); OnPropertyChanged(nameof(PreviewBackground)); } }
    public bool PreviewGame { get=>_previewGame; set { if (_previewGame == value) return; _previewGame=value; if (value) PreviewLight=false; OnPropertyChanged(); OnPropertyChanged(nameof(PreviewBackground)); } }
    public double PreviewZoom { get=>_previewZoom; set { _previewZoom=value; OnPropertyChanged(); } }
    public string PreviewBackground => PreviewGame ? "#253342" : PreviewLight ? "#E8EEF4" : "#080B10";
    public ICommand SaveCommand { get; } public ICommand ResetCommand { get; } public ICommand ActivateCommand { get; } public ICommand DeactivateCommand { get; }
    public ICommand LoadCommand { get; } public ICommand DeleteCommand { get; } public ICommand DuplicateCommand { get; } public ICommand ImportCommand { get; } public ICommand ExportCommand { get; }
    public ICommand ColorCommand { get; } public ICommand StyleCommand { get; } public ICommand ToggleFavoriteCommand { get; }
    public void Shutdown() { Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= DisplaySettingsChanged; DetachShortcuts(); _overlay?.Close(); _overlay=null; }
    public void AttachWindow(Window window)
    {
        AttachShortcuts(window);
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += DisplaySettingsChanged;
        if (RncsSettingsService.Current.Values.OverlayStartsEnabled) SetOverlay(true);
    }
    private void DisplaySettingsChanged(object? sender, EventArgs e)
    {
        Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            Monitors = new CrosshairMonitorService().GetMonitors();
            _selectedMonitor = FindPreferredMonitor();
            OnPropertyChanged(nameof(Monitors));
            OnPropertyChanged(nameof(SelectedMonitor));
            if (IsOverlayActive) SetOverlay(true);
        });
    }
    private void NotifyConfig() { Configuration.NotifyAppearanceChanged(); OnPropertyChanged(nameof(Configuration)); OnPropertyChanged(nameof(Name)); OnPropertyChanged(nameof(Style)); OnPropertyChanged(nameof(SelectedShape)); OnPropertyChanged(nameof(Color)); OnPropertyChanged(nameof(Red)); OnPropertyChanged(nameof(Green)); OnPropertyChanged(nameof(Blue)); OnPropertyChanged(nameof(Hue)); OnPropertyChanged(nameof(Size)); OnPropertyChanged(nameof(Thickness)); OnPropertyChanged(nameof(Gap)); OnPropertyChanged(nameof(Opacity)); OnPropertyChanged(nameof(OutlineEnabled)); OnPropertyChanged(nameof(OutlineColor)); OnPropertyChanged(nameof(OutlineThickness)); OnPropertyChanged(nameof(CenterDotEnabled)); OnPropertyChanged(nameof(CenterDotSize)); OnPropertyChanged(nameof(CenterDotColor)); OnPropertyChanged(nameof(CenterDotOpacity)); OnPropertyChanged(nameof(Rotation)); OnPropertyChanged(nameof(OuterCircleEnabled)); OnPropertyChanged(nameof(OuterCircleSize)); OnPropertyChanged(nameof(HorizontalOnly)); OnPropertyChanged(nameof(VerticalOnly)); OnPropertyChanged(nameof(TopEnabled)); OnPropertyChanged(nameof(BottomEnabled)); OnPropertyChanged(nameof(LeftEnabled)); OnPropertyChanged(nameof(RightEnabled)); _overlay?.UpdateConfiguration(Configuration); }
    private MediaColor ParseColor() { try { return (MediaColor)MediaColorConverter.ConvertFromString(Color)!; } catch { return MediaColors.DeepSkyBlue; } }
    private void SetRgb(int r,int g,int b) { r=Math.Clamp(r,0,255); g=Math.Clamp(g,0,255); b=Math.Clamp(b,0,255); Color=$"#{r:X2}{g:X2}{b:X2}"; }
    private double GetHue() { var c=ParseColor(); double r=c.R/255d,g=c.G/255d,b=c.B/255d,max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b)),d=max-min; if(d==0)return 0; double h=max==r?60*((g-b)/d%6):max==g?60*((b-r)/d+2):60*((r-g)/d+4); return (h+360)%360; }
    private void SetHue(double hue) { double h=((hue%360)+360)%360, chroma=1, x=chroma*(1-Math.Abs((h/60)%2-1)), r=0,g=0,b=0; if(h<60){r=chroma;g=x;} else if(h<120){r=x;g=chroma;} else if(h<180){g=chroma;b=x;} else if(h<240){g=x;b=chroma;} else if(h<300){r=x;b=chroma;} else {r=chroma;b=x;} Color=$"#{(int)(r*255):X2}{(int)(g*255):X2}{(int)(b*255):X2}"; }
    internal CrosshairConfiguration? StoreNamedProfile(CrosshairConfiguration source, string name, bool create)
    {
        var copy = source.Clone();
        copy.Name = name;
        if (create) copy.Id = Guid.NewGuid().ToString("N");
        copy.Category = "Personnalisés";
        try
        {
            _storage.Save(copy);
            if (create)
            {
                SavedCrosshairs.Add(copy);
                Configuration = copy.Clone();
            }
            else
            {
                SavedCrosshairs[SavedCrosshairs.IndexOf(source)] = copy;
                if (Configuration.Id == copy.Id) Name = name;
            }
            Status = $"« {name} » enregistré.";
            return copy;
        }
        catch (Exception ex) { Status = $"Enregistrement impossible : {ex.Message}"; return null; }
    }
    private void Save() { try { if (string.IsNullOrWhiteSpace(Name)) { Status="Donne un nom au crosshair avant de le sauvegarder."; return; } Configuration.Category="Personnalisés"; _storage.Save(Configuration); var existing=SavedCrosshairs.FirstOrDefault(x=>x.Id==Configuration.Id); if(existing is null) SavedCrosshairs.Add(Configuration.Clone()); else { var i=SavedCrosshairs.IndexOf(existing); SavedCrosshairs[i]=Configuration.Clone(); } Status=$"« {Name} » sauvegardé."; } catch(Exception ex) { Status=$"Sauvegarde impossible : {ex.Message}"; }
    }
    private void Delete(CrosshairConfiguration config)
    {
        try { _storage.Delete(config); SavedCrosshairs.Remove(config); Status=$"« {config.Name} » supprimé."; }
        catch (Exception ex) { Status=$"Suppression impossible : {ex.Message}"; }
    }
    private void Duplicate(CrosshairConfiguration config)
    {
        try { var copy=config.Clone(); copy.Id=Guid.NewGuid().ToString("N"); copy.Name=$"{config.Name} (copie)"; copy.Category="Personnalisés"; _storage.Save(copy); SavedCrosshairs.Add(copy); Status=$"Copie « {copy.Name} » créée."; }
        catch (Exception ex) { Status=$"Duplication impossible : {ex.Message}"; }
    }
    private void ToggleFavorite(CrosshairConfiguration config)
    {
        var old=config.IsFavorite;
        try { config.IsFavorite=!old; _storage.SetFavorite(config); OnPropertyChanged(nameof(Favorites)); Status=config.IsFavorite?$"« {config.Name} » ajouté aux favoris.":$"« {config.Name} » retiré des favoris."; }
        catch (Exception ex) { config.IsFavorite=old; Status=$"Mise à jour du favori impossible : {ex.Message}"; }
    }
    private void SavePreferences() { try { RncsSettingsService.Current.Save(); } catch (Exception ex) { Status=$"Préférence non enregistrée : {ex.Message}"; } }
    private void SetOverlay(bool visible)
    {
        if (!visible)
        {
            _overlay?.Hide();
            IsOverlayActive = false;
            Status = $"Crosshair masqué. {SelectedHotkey} permet de le réafficher.";
            return;
        }
        try
        {
            var monitor = SelectedMonitor ?? throw new InvalidOperationException("Aucun écran actif détecté.");
            _overlay ??= new CrosshairOverlayWindow();
            _overlay.ShowOnMonitor(monitor);
            _overlay.UpdateConfiguration(Configuration);
            IsOverlayActive = true;
            Status = $"Crosshair affiché au centre de {monitor.Name}. {SelectedHotkey} permet de le masquer ou l’afficher.";
        }
        catch (Exception ex)
        {
            _overlay?.Hide();
            IsOverlayActive = false;
            Status = $"Activation impossible : {ex.Message}";
        }
    }
    private void Import() { var dlg=new OpenFileDialog { Filter="Configuration crosshair (*.json)|*.json", Title="Importer un crosshair" }; if(dlg.ShowDialog()!=true)return; try { var c=CrosshairStorageService.Import(dlg.FileName)!; _storage.Save(c); SavedCrosshairs.Add(c); Configuration=c.Clone(); Status="Crosshair importé."; } catch(Exception ex) { Status=$"Import refusé : {ex.Message}"; } }
    private void Export() { var dlg=new SaveFileDialog { Filter="Configuration crosshair (*.json)|*.json", FileName=$"{Name}.json" }; if(dlg.ShowDialog()!=true)return; try { CrosshairStorageService.Export(Configuration,dlg.FileName); Status="Fichier JSON exporté."; } catch(Exception ex) { Status=$"Export impossible : {ex.Message}"; } }
}


