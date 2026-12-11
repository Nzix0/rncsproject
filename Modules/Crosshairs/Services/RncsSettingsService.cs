using System.IO;
using System.Text.Json;

namespace RncsProject.Modules.Crosshairs.Services;

/// <summary>Persists user preferences without adding a third party settings package.</summary>
public sealed class RncsSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, MaxDepth = 8 };
    public static RncsSettingsService Current { get; } = new();
    public string FilePath { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RncsProject", "settings.json");
    public RncsSettings Values { get; private set; }

    private RncsSettingsService()
    {
        try
        {
            if (File.Exists(FilePath) && new FileInfo(FilePath).Length <= 64_000)
                Values = JsonSerializer.Deserialize<RncsSettings>(File.ReadAllText(FilePath), JsonOptions) ?? new();
            else Values = new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Values = new();
        }
        Values.Normalize();
    }

    public void Save()
    {
        Values.Normalize();
        var directory = Path.GetDirectoryName(FilePath)!;
        Directory.CreateDirectory(directory);
        var temporary = FilePath + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(Values, JsonOptions));
            File.Move(temporary, FilePath, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}

public sealed class RncsSettings
{
    public List<string> SavedColors { get; set; } = ["#FFFFFF", "#FF0000", "#FF8000", "#FFFF00", "#00FF00", "#00FFFF", "#0000FF", "#9900FF", "#FF66BB"];
    public string Hotkey { get; set; } = "F1";
    public Dictionary<string,string> EditorKeys { get; set; } = new();
    public string Theme { get; set; } = "Sombre";
    public bool AnimationsEnabled { get; set; } = true;
    public double GlowIntensity { get; set; } = 50;
    public bool OverlayStartsEnabled { get; set; }
    public string MonitorName { get; set; } = "";
    public string? MonitorDeviceName { get; set; }
    public bool LaunchWithWindows { get; set; }
    public bool MinimizeToTray { get; set; }
    public bool NotificationsEnabled { get; set; } = true;
    public string CrosshairFolder { get; set; } = "";

    public void Normalize()
    {
        EditorKeys ??= new();
        if (Hotkey != "" && ShortcutGesture.Parse(Hotkey) is null) Hotkey = "F6";
        if (Theme is not ("Sombre" or "Clair")) Theme = "Sombre";
        GlowIntensity = double.IsFinite(GlowIntensity) ? Math.Clamp(GlowIntensity, 0, 100) : 50;
        if (MonitorName.Length > 120) MonitorName = "";
        if (CrosshairFolder.Length > 1024) CrosshairFolder = "";
    }
}
