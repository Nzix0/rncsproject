using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RncsProject.ViewModels;

public sealed class FilterViewModel : ViewModelBase
{
    public enum FilterKind
    {
        // IDs below 12 belong to the former filters stored in older JSON files.
        Vivid = 12, Vibrant, Enhanced, UltraVibrant, Natural, Cinematic
    }

    public sealed record FilterOption(FilterKind Kind, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed record Settings(FilterKind Filter = FilterKind.Natural, int Intensity = 100,
        int Saturation = 100, int Vibrance = 0);

    public sealed record FilterProfile(string Name, FilterKind Filter, int Intensity, int Saturation, int Vibrance)
    {
        public override string ToString() => $"{Name} · {Saturation} %";
    }

    private static readonly string DefaultSettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "RncsProject", "color-filter.json");

    private readonly string _settingsPath;
    private readonly string _profilesPath;
    private string _profileName = "";
    private FilterProfile? _selectedProfile;
    private readonly Lazy<BitmapSource> _original = new(LoadPreview);
    private Settings _settings = new();
    private BitmapSource? _preview;
    private string _status = "";

    public FilterViewModel() : this(DefaultSettingsPath) { }

    internal FilterViewModel(string settingsPath)
    {
        _settingsPath = settingsPath;
        _profilesPath = Path.ChangeExtension(settingsPath, ".profiles.json");
        try
        {
            if (File.Exists(_settingsPath) &&
                JsonSerializer.Deserialize<Settings>(File.ReadAllText(_settingsPath)) is { } saved)
            {
                _settings = saved with
                {
                    Intensity = Math.Clamp(saved.Intensity, 0, 100),
                    Filter = SupportedFilter(saved.Filter),
                    Saturation = Math.Clamp(saved.Saturation, 100, 160),
                    Vibrance = Math.Clamp(saved.Vibrance, 0, 100)
                };
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _status = "Impossible de charger les réglages sauvegardés.";
        }

        ToggleCommand = new RelayCommand(_ => ToggleDesktop());
        ResetCommand = new RelayCommand(_ => { if (!DesktopColorFilter.Active || ToggleDesktop()) Update(new Settings()); });
        SaveProfileCommand = new RelayCommand(_ => SaveProfile(), _ => !string.IsNullOrWhiteSpace(ProfileName));
        LoadProfileCommand = new RelayCommand(_ => LoadProfile(), _ => SelectedProfile is not null);
        DeleteProfileCommand = new RelayCommand(_ => DeleteProfile(), _ => SelectedProfile is not null);
        try
        {
            if (File.Exists(_profilesPath))
                foreach (var profile in JsonSerializer.Deserialize<FilterProfile[]>(File.ReadAllText(_profilesPath)) ?? [])
                    if (profile is not null && !string.IsNullOrWhiteSpace(profile.Name))
                        Profiles.Add(profile with { Filter = SupportedFilter(profile.Filter) });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _status = "Impossible de charger les profils.";
        }
    }

    public IReadOnlyList<FilterOption> Filters { get; } =
    [
        new(FilterKind.Vivid, "Vivid"), new(FilterKind.Vibrant, "Vibrant"),
        new(FilterKind.Enhanced, "Enhanced"), new(FilterKind.UltraVibrant, "Ultra Vibrant"),
        new(FilterKind.Natural, "Natural"), new(FilterKind.Cinematic, "Cinematic")
    ];

    private static FilterKind SupportedFilter(FilterKind filter) =>
        Enum.IsDefined(filter) ? filter : FilterKind.Natural;

    public FilterKind SelectedFilter
    {
        get => _settings.Filter;
        set => Update(_settings with { Filter = value });
    }

    public int Intensity { get => _settings.Intensity; set => Update(_settings with { Intensity = value }); }
    public int Saturation { get => _settings.Saturation; set => Update(_settings with { Saturation = value }); }
    public int Vibrance { get => _settings.Vibrance; set => Update(_settings with { Vibrance = value }); }
    public string ToggleLabel => DesktopColorFilter.Active ? "Désactiver" : "Activer";
    public string PreviewLabel => DesktopColorFilter.Active ? "Appliqué au bureau" : "Aperçu avant activation";
    public string Status => _status;
    public ICommand ToggleCommand { get; }
    public ICommand ResetCommand { get; }
    public BitmapSource Original => _original.Value;
    public BitmapSource Preview => _preview ??= Render();

    private void Update(Settings settings)
    {
        if (settings == _settings) return;
        _settings = settings;
        _preview = null;
        _status = TryWrite(_settingsPath, _settings) ? "" : "Impossible de sauvegarder les réglages.";
        if (DesktopColorFilter.Active && !DesktopColorFilter.Apply(BuildMatrix()))
            _status = "Windows n’a pas confirmé le nouveau filtre.";
        OnPropertyChanged(string.Empty);
    }

    private static BitmapSource LoadPreview()
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri("pack://application:,,,/RncsProject;component/Resources/Images/Arena.png");
        bitmap.DecodePixelWidth = 480;
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        var source = new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        source.Freeze();
        return source;
    }

    private BitmapSource Render()
    {
        var settings = _settings;
        var source = Original;
        if (DesktopColorFilter.Active || settings.Intensity == 0)
            return source;

        int stride = source.PixelWidth * 4;
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        var matrix = BuildMatrix();
        for (int i = 0; i < pixels.Length; i += 4)
        {
            double b = pixels[i], g = pixels[i + 1], r = pixels[i + 2];
            pixels[i] = ClampColor(r * matrix[2] + g * matrix[7] + b * matrix[12] + 255 * matrix[22]);
            pixels[i + 1] = ClampColor(r * matrix[1] + g * matrix[6] + b * matrix[11] + 255 * matrix[21]);
            pixels[i + 2] = ClampColor(r * matrix[0] + g * matrix[5] + b * matrix[10] + 255 * matrix[20]);
        }

        var result = BitmapSource.Create(source.PixelWidth, source.PixelHeight, source.DpiX, source.DpiY,
            PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }

    private static double Luma(double r, double g, double b) => .2126 * r + .7152 * g + .0722 * b;
    private static double Mix(double from, double to, double amount) => from + (to - from) * amount;
    private static double ContrastChannel(double value, double contrast) => (value - 127.5) * contrast + 127.5;

    private static byte ClampColor(double value) => (byte)Math.Round(Math.Clamp(value, 0, 255));

    private bool ToggleDesktop()
    {
        bool success = DesktopColorFilter.Active ? DesktopColorFilter.Restore() : DesktopColorFilter.Apply(BuildMatrix());
        _status = success ? "" : "Windows n’a pas confirmé le changement du filtre.";
        _preview = null;
        OnPropertyChanged(string.Empty);
        return success;
    }

    internal float[] BuildMatrix()
    {
        var matrix = new float[25];
        matrix[18] = matrix[24] = 1;
        var offset = Transform(0, 0, 0);
        SetRow(0, Transform(255, 0, 0));
        SetRow(1, Transform(0, 255, 0));
        SetRow(2, Transform(0, 0, 255));
        matrix[20] = (float)(offset.R / 255);
        matrix[21] = (float)(offset.G / 255);
        matrix[22] = (float)(offset.B / 255);
        return matrix;

        void SetRow(int row, (double R, double G, double B) color)
        {
            matrix[row * 5] = (float)((color.R - offset.R) / 255);
            matrix[row * 5 + 1] = (float)((color.G - offset.G) / 255);
            matrix[row * 5 + 2] = (float)((color.B - offset.B) / 255);
        }
    }

    private (double R, double G, double B) Transform(double r, double g, double b)
    {
        var settings = _settings;
        var (boost, contrast, room) = settings.Filter switch
        {
            FilterKind.Vivid => (.24, 1.00, .025),
            FilterKind.Vibrant => (.38, 1.00, .045),
            FilterKind.Enhanced => (.18, 1.05, .025),
            FilterKind.UltraVibrant => (.58, 1.00, .075),
            FilterKind.Cinematic => (.23, 1.09, .055),
            _ => (.09, 1.00, .012)
        };
        double intensity = settings.Intensity / 100.0;
        double vibrance = settings.Vibrance / 100.0;
        double chromaGain = settings.Saturation / 100.0 + boost + vibrance * .32;
        // The desktop API accepts a linear matrix. Vibrance reserves some headroom
        // while increasing chroma, instead of introducing a tint or a second effect.
        double headroom = room + vibrance * .07;
        double luma = Luma(r, g, b);
        double tone = ContrastChannel(luma, contrast) * (1 - 2 * headroom) + 255 * headroom;
        return (Adjust(r), Adjust(g), Adjust(b));

        double Adjust(double channel) => Mix(channel, tone + (channel - luma) * chromaGain, intensity);
    }

    public ObservableCollection<FilterProfile> Profiles { get; } = [];
    public RelayCommand SaveProfileCommand { get; }
    public RelayCommand LoadProfileCommand { get; }
    public RelayCommand DeleteProfileCommand { get; }

    public string ProfileName
    {
        get => _profileName;
        set
        {
            if (_profileName == value) return;
            _profileName = value;
            OnPropertyChanged();
            SaveProfileCommand.Refresh();
        }
    }

    public FilterProfile? SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            if (_selectedProfile == value) return;
            _selectedProfile = value;
            OnPropertyChanged();
            LoadProfileCommand.Refresh();
            DeleteProfileCommand.Refresh();
        }
    }

    private void SaveProfile()
    {
        var name = ProfileName.Trim();
        if (Profiles.Any(profile => StringComparer.OrdinalIgnoreCase.Equals(profile.Name, name)))
        {
            SetStatus("Ce nom de profil existe déjà.");
            return;
        }

        var profile = new FilterProfile(name, SelectedFilter, Intensity, Saturation, Vibrance);
        if (!TryWrite(_profilesPath, Profiles.Append(profile).ToArray()))
        {
            SetStatus("Impossible de sauvegarder le profil.");
            return;
        }

        Profiles.Add(profile);
        SelectedProfile = profile;
        ProfileName = "";
        SetStatus("Profil sauvegardé.");
    }

    private void LoadProfile()
    {
        if (SelectedProfile is not { } profile) return;
        var settings = new Settings(profile.Filter, Math.Clamp(profile.Intensity, 0, 100),
            Math.Clamp(profile.Saturation, 100, 160), Math.Clamp(profile.Vibrance, 0, 100));
        if (settings != _settings)
        {
            Update(settings);
            if (!string.IsNullOrEmpty(Status)) return;
        }
        SetStatus("Profil chargé.");
    }

    private void DeleteProfile()
    {
        if (SelectedProfile is not { } profile) return;
        if (!TryWrite(_profilesPath, Profiles.Where(item => item != profile).ToArray()))
        {
            SetStatus("Impossible de supprimer le profil.");
            return;
        }

        SelectedProfile = null;
        Profiles.Remove(profile);
        SetStatus("Profil supprimé.");
    }

    private void SetStatus(string status)
    {
        _status = status;
        OnPropertyChanged(nameof(Status));
    }

    private static bool TryWrite<T>(string path, T data)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temporary, JsonSerializer.Serialize(data));
            File.Move(temporary, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }
}


