using RncsProject.Modules.Resolution;
using RncsProject.Modules.Crosshairs.Overlay;
using System.IO;
using System.Windows;
using System.Windows.Media;
using RncsProject.Modules.Crosshairs.Models;
using RncsProject.Modules.Crosshairs.Rendering;
using RncsProject.Modules.Crosshairs.Services;

var checks = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException($"ÉCHEC : {description}");
    checks++;
    Console.WriteLine($"OK : {description}");
}

Check(CrosshairOverlayWindow.CenterOverlay(new Int32Rect(100, 160, 1280, 720)) ==
    new Int32Rect(260, 160, 960, 720), "crosshair centré dans la zone cliente fenêtrée");
Check(CrosshairOverlayWindow.CenterOverlay(new Int32Rect(-1920, 0, 1920, 1080)) ==
    new Int32Rect(-1440, 60, 960, 960), "crosshair centré en plein écran sur un moniteur à gauche");

var configuration = new CrosshairConfiguration();
Check(configuration.IsValid(), "configuration neuve valide");
configuration.Size = 101;
Check(!configuration.IsValid(), "taille hors limites refusée");
configuration.Size = 12;
configuration.Color = "pas-une-couleur";
Check(!configuration.IsValid(), "couleur invalide refusée");
configuration.Color = "#38BDF8";

foreach (var style in Enum.GetValues<CrosshairStyle>())
{
    configuration.Style = style;
    var group = new DrawingGroup();
    using (var context = group.Open()) CrosshairRenderer.Draw(context, configuration, 240, 160);
    Check(group.Children.Count > 0, $"rendu {style} non vide");
}

var temp = Path.Combine(Path.GetTempPath(), "RncsProject-Regression-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temp);
try
{
    var colorPath = Path.Combine(temp, "color-filter.json");
    File.WriteAllText(colorPath, """{"Filter":3,"Intensity":63,"Saturation":130}""");
    var colors = new RncsProject.ViewModels.FilterViewModel(colorPath);
    Check(colors.SelectedFilter == RncsProject.ViewModels.FilterViewModel.FilterKind.Natural &&
        colors.Intensity == 63 && colors.Saturation == 130, "migration du filtre précédent avec conservation des réglages");
    var matrices = new HashSet<string>();
    foreach (var filter in colors.Filters)
    {
        colors.SelectedFilter = filter.Kind;
        float[] matrix = colors.BuildMatrix();
        double GrayChannel(int channel) => .5 * (matrix[channel] + matrix[5 + channel] + matrix[10 + channel]) + matrix[20 + channel];
        Check(Math.Abs(GrayChannel(0) - GrayChannel(1)) < .00001 &&
            Math.Abs(GrayChannel(1) - GrayChannel(2)) < .00001, $"{filter.Label} préserve les gris neutres");
        matrices.Add(string.Join(",", matrix));
    }
    Check(matrices.Count == 6, "six matrices de couleur distinctes");
    colors.Intensity = 0;
    Check(colors.BuildMatrix().Select((value, index) => value == (index % 6 == 0 ? 1f : 0f)).All(equal => equal),
        "intensité nulle neutre");
    colors.Intensity = 74;
    colors.Vibrance = 39;
    var restored = new RncsProject.ViewModels.FilterViewModel(colorPath);
    Check(restored.SelectedFilter == colors.SelectedFilter && restored.Intensity == 74 && restored.Vibrance == 39,
        "sauvegarde automatique du filtre et des curseurs");

    var resolution = ResolutionProfile.Default with
    {
        Id = Guid.NewGuid(), Name = "4:3", Width = 1440, Height = 1080,
        Scaling = RenderScaling.Étirer, FactorX = 1.5, FactorY = 0.75, RefreshRate = 144
    };
    Check(AspectRatio.Label(1440, 1080) == "4:3" &&
        AspectRatio.Label(1366, 768) == "16:9" &&
        AspectRatio.Label(1920, 1200) == "16:10" &&
        AspectRatio.Label(1280, 1024) == "5:4", "formats affichés pour les modes usuels");
    Check(!(resolution with { RefreshRate = 0 }).IsValid, "fréquence interne invalide rejetée");
    var fit = ResolutionScaler.Place(1440, 1080, 1920, 1080, RenderScaling.Ajuster);
    var fill = ResolutionScaler.Place(1440, 1080, 1920, 1080, RenderScaling.Remplir);
    var stretch = ResolutionScaler.Place(1440, 1080, 1920, 1080, RenderScaling.Étirer);
    Check(fit == new Rect(240, 0, 1440, 1080), "ajustement 4:3 centré avec bandes");
    Check(fill == new Rect(0, -180, 1920, 1440), "remplissage 4:3 avec recadrage proportionnel");
    Check(stretch == new Rect(0, 0, 1920, 1080), "étirement 4:3 sur toute la surface");
    Check(MouseSensitivityEngine.Factors(resolution, stretch, 1920, 1080) == new Vector(0.75, 1),
        "compensation automatique distincte sur X et Y");
    Check(MouseSensitivityEngine.Factors(resolution with { Compensation = MouseCompensation.Manuelle }, stretch, 1920, 1080)
        == new Vector(1.5, 0.75), "compensation manuelle indépendante");
    Check(MouseSensitivityEngine.Factors(resolution with { Compensation = MouseCompensation.Désactivée }, stretch, 1920, 1080)
        == new Vector(1, 1), "compensation désactivée");
    Check(!(resolution with { Width = 8192, Height = 8192 }).IsValid, "limite d’allocation de la surface");
    var resolutionDirectory = Path.Combine(temp, "resolution");
    var resolutionStore = new ResolutionProfileStore(resolutionDirectory);
    resolutionStore.Write([resolution]);
    Check(new ResolutionProfileStore(resolutionDirectory).Read().Single() == resolution, "profil de résolution complet relu");
    resolutionStore.Write([resolution with { Name = "Renommé" }]);
    Check(resolutionStore.Read().Single().Name == "Renommé", "profil de résolution modifié");
    resolutionStore.Write([]);
    Check(resolutionStore.Read().Count == 0, "profil de résolution supprimé");
    var legacyDirectory = Directory.CreateDirectory(Path.Combine(temp, "legacy")).FullName;
    File.WriteAllText(Path.Combine(legacyDirectory, "custom-resolutions.json"),
        """[{"Width":1440,"Height":1080,"Hz":60},{"Width":1440,"Height":1080,"Hz":144}]""");
    var migrated = new ResolutionProfileStore(legacyDirectory).Read().Single();
    Check(migrated.Width == 1440 && migrated.Height == 1080 &&
        new ResolutionProfileStore(legacyDirectory).Read().Single() == migrated, "migration durable des anciennes dimensions");
    var profiles = Path.Combine(temp, "profiles");
    var storage = new CrosshairStorageService(profiles);
    configuration.Name = "Profil de test";
    configuration.IsFavorite = true;
    storage.Save(configuration);
    var loaded = storage.LoadAll();
    Check(loaded.Count == 1 && loaded[0].IsFavorite && loaded[0].Name == configuration.Name, "sauvegarde et favori rechargés");
    var exportPath = Path.Combine(temp, "export.json");
    CrosshairStorageService.Export(loaded[0], exportPath);
    var imported = CrosshairStorageService.Import(exportPath);
    Check(imported is not null && imported.Name == configuration.Name && imported.Id != loaded[0].Id, "export et import avec nouvel identifiant");
    storage.Delete(loaded[0]);
    Check(storage.LoadAll().Count == 0, "suppression du profil");
    var oversized = Path.Combine(temp, "oversized.json");
    File.WriteAllBytes(oversized, new byte[256_001]);
    try { CrosshairStorageService.Import(oversized); Check(false, "limite de taille import"); }
    catch (InvalidDataException) { Check(true, "import volumineux refusé avant lecture JSON"); }
}
finally { Directory.Delete(temp, true); }

Console.WriteLine($"{checks} vérifications réussies.");
