using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using RncsProject.Modules.Crosshairs.Models;
using RncsProject.Modules.Crosshairs.Services;
using RncsProject.ViewModels;

namespace RncsProject.Modules.Crosshairs.ViewModels;

public sealed class CrosshairLibraryViewModel : ViewModelBase
{
    private readonly CrosshairEditorViewModel _editor;
    private string _search=""; private string _category="Toutes"; private string _sort="Nom";
    public CrosshairLibraryViewModel(CrosshairEditorViewModel editor)
    {
        _editor=editor; Presets=editor.AllPresets; SavedCrosshairs=editor.SavedCrosshairs;
        UseCommand=new RelayCommand(OpenInEditor); FavoriteCommand=editor.ToggleFavoriteCommand;
        PreviewCommand=new RelayCommand(OpenPreview); ClosePreviewCommand=new RelayCommand(_ => IsPreviewOpen=false);
        UsePreviewCommand=new RelayCommand(_ => { if (PreviewConfiguration is not null) OpenInEditor(PreviewConfiguration); IsPreviewOpen=false; });
        SavedCrosshairs.CollectionChanged += ItemsChanged;
        foreach (var item in Presets.Concat(SavedCrosshairs)) item.PropertyChanged += FavoriteChanged;
    }
    private void OpenInEditor(object? parameter) { if(parameter is not CrosshairConfiguration config) return; _editor.LoadForEditing(config); IsPreviewOpen=false; NavigateToEditor?.Invoke(this,EventArgs.Empty); }
    private void OpenPreview(object? parameter) { if (parameter is not CrosshairConfiguration config) return; PreviewConfiguration=config.Clone(); IsPreviewOpen=true; }
    private void ItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null) foreach (CrosshairConfiguration item in e.OldItems) item.PropertyChanged -= FavoriteChanged;
        if (e.NewItems is not null) foreach (CrosshairConfiguration item in e.NewItems) item.PropertyChanged += FavoriteChanged;
        OnPropertyChanged(nameof(Filtered));
    }
    private void FavoriteChanged(object? sender, PropertyChangedEventArgs e) { if (e.PropertyName == nameof(CrosshairConfiguration.IsFavorite)) OnPropertyChanged(nameof(Filtered)); }
    public IReadOnlyList<CrosshairConfiguration> Presets { get; } public ObservableCollection<CrosshairConfiguration> SavedCrosshairs { get; }
    public string Search { get=>_search; set { _search=value; OnPropertyChanged(); OnPropertyChanged(nameof(Filtered)); } }
    public string Category { get=>_category; set { _category=value; OnPropertyChanged(); OnPropertyChanged(nameof(Filtered)); } }
    public string Sort { get=>_sort; set { _sort=value; OnPropertyChanged(); OnPropertyChanged(nameof(Filtered)); } }
    private bool _isPreviewOpen;
    private CrosshairConfiguration? _previewConfiguration;
    public bool IsPreviewOpen { get=>_isPreviewOpen; private set { _isPreviewOpen=value; OnPropertyChanged(); } }
    public CrosshairConfiguration? PreviewConfiguration { get=>_previewConfiguration; private set { _previewConfiguration=value; OnPropertyChanged(); } }
    public IReadOnlyList<string> Categories { get; }=["Toutes","Classiques","Minimalistes","PointsCentraux","Cercles","Compétitifs","Personnalisés","Favoris"];
    public IReadOnlyList<string> SortOptions { get; }=["Nom","Style","Couleur"];
    public IEnumerable<CrosshairConfiguration> Filtered { get { var all=Presets.Concat(SavedCrosshairs.Where(saved => Presets.All(preset => preset.Id != saved.Id))); if(!string.IsNullOrWhiteSpace(Search)) all=all.Where(x=>x.Name.Contains(Search,StringComparison.OrdinalIgnoreCase)); if(Category=="Favoris")all=all.Where(x=>x.IsFavorite); else if(Category=="PointsCentraux")all=all.Where(x=>x.CenterDotEnabled || x.Style is CrosshairStyle.Dot or CrosshairStyle.CrossDot or CrosshairStyle.CircleDot); else if(Category!="Toutes")all=all.Where(x=>string.Equals(x.Category, Category, StringComparison.OrdinalIgnoreCase)); return Sort switch { "Style"=>all.OrderBy(x=>x.Style), "Couleur"=>all.OrderBy(x=>x.Color), _=>all.OrderBy(x=>x.Name) }; } }
    public ICommand UseCommand { get; } public ICommand FavoriteCommand { get; } public ICommand PreviewCommand { get; }
    public ICommand ClosePreviewCommand { get; } public ICommand UsePreviewCommand { get; }
    public ICommand ImportCommand => _editor.ImportCommand;
    public event EventHandler? NavigateToEditor;
}
