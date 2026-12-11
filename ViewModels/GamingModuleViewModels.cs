using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using RncsProject.Modules.Crosshairs.Models;
using RncsProject.Modules.Crosshairs.Services;
using RncsProject.Modules.Crosshairs.ViewModels;

namespace RncsProject.ViewModels;

public sealed class SoundViewModel : ViewModelBase
{
    private double _bass = 50, _volume = 50, _presence = 50, _treble = 50, _boost = 0;
    private string _status = "Réglages de démonstration uniquement : aucun périphérique audio n’est modifié.";
    public SoundViewModel() { ResetCommand = new RelayCommand(_ => Reset()); ApplyCommand = new RelayCommand(_ => Status = "Traitement audio non intégré : aucun changement audio n’a été appliqué."); }
    public double Bass { get => _bass; set { _bass = Math.Clamp(value, 0, 100); OnPropertyChanged(); } }
    public double Volume { get => _volume; set { _volume = Math.Clamp(value, 0, 100); OnPropertyChanged(); } }
    public double Presence { get => _presence; set { _presence = Math.Clamp(value, 0, 100); OnPropertyChanged(); } }
    public double Treble { get => _treble; set { _treble = Math.Clamp(value, 0, 100); OnPropertyChanged(); } }
    public double Boost { get => _boost; set { _boost = Math.Clamp(value, 0, 100); OnPropertyChanged(); } }
    public string Status { get => _status; private set { _status = value; OnPropertyChanged(); } }
    public ICommand ResetCommand { get; }
    public ICommand ApplyCommand { get; }
    private void Reset() { Bass = Volume = Presence = Treble = 50; Boost = 0; Status = "Réglages réinitialisés. Aucun traitement audio n’est disponible pour l’instant."; }
}

public sealed class FpsViewModel
{
    public FpsViewModel()
    {
        Options = new ObservableCollection<SystemOptimizationOption>
        {
            new("Mode d’alimentation", "Ouvre une étape dédiée pour choisir un profil Windows réversible."),
            new("Applications en arrière-plan", "Permettra d’examiner les applications avant toute action."),
            new("Effets visuels", "Aucun réglage Windows ne sera appliqué dans cette étape."),
        };
        ResetSelectionCommand = new RelayCommand(_ => { foreach (var item in Options) item.IsSelected = false; });
    }
    public string Title { get; } = "FPS";
    public string Description { get; } = "Centre d’optimisations système, sans changement Windows automatique.";
    public string Status { get; } = "Aucune optimisation n’est appliquée ni aucun gain FPS estimé.";
    public ObservableCollection<SystemOptimizationOption> Options { get; }
    public ICommand ResetSelectionCommand { get; }
}

public sealed class SystemOptimizationOption(string name, string description) : INotifyPropertyChanged
{
    private bool _isSelected;
    public string Name { get; } = name;
    public string Description { get; } = description;
    public bool IsSelected { get => _isSelected; set { if (_isSelected == value) return; _isSelected = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected))); } }
    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class MouseToolViewModel
{
    public string Title { get; } = "Souris";
    public string Description { get; } = "Zone dédiée au test de la souris. La mesure matérielle sera intégrée ultérieurement.";
    public string PollingRate { get; } = "— Hz";
    public string MeasurementStatus { get; } = "Aucune mesure en cours";
}

public sealed class BarToolViewModel
{
    public string Title { get; } = "Barre";
    public string Description { get; } = "L’espace de la barre RNCS est prêt pour son futur module.";
    public string Status { get; } = "Fonctionnement en préparation — aucune action système ni de jeu n’est effectuée.";
}

public sealed class OverlayPageViewModel
{
    private readonly CrosshairEditorViewModel _editor;
    private readonly ICommand _navigate;
    public OverlayPageViewModel(CrosshairEditorViewModel editor, ICommand navigate) { _editor = editor; _navigate = navigate; }
    public CrosshairEditorViewModel Editor => _editor;
    public ICommand OpenEditorCommand => new RelayCommand(_ => _navigate.Execute("Customizer"));
}
