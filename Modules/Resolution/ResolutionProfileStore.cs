using System.IO;
using System.Text.Json;

namespace RncsProject.Modules.Resolution;

internal sealed class ResolutionProfileStore
{
    private readonly string _directory;
    
    internal ResolutionProfileStore(string? directory = null) =>
        _directory = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RncsProject");

    private string ProfilePath => Path.Combine(_directory, "resolution-profiles.json");

    internal IReadOnlyList<ResolutionProfile> Read()
    {
        if (File.Exists(ProfilePath))
            return JsonSerializer.Deserialize<ResolutionProfile[]>(File.ReadAllText(ProfilePath))?
                .Where(profile => profile is { IsValid: true, Id: var id } && id != Guid.Empty).ToArray() ?? [];

        var legacyPath = Path.Combine(_directory, "custom-resolutions.json");
        if (!File.Exists(legacyPath)) return [];
        var legacy = JsonSerializer.Deserialize<LegacyResolution[]>(File.ReadAllText(legacyPath)) ?? [];
        var imported = legacy.Where(mode => mode is not null).DistinctBy(mode => (mode.Width, mode.Height))
            .Select(mode => ResolutionProfile.Default with
            {
                Id = Guid.NewGuid(), Name = $"{mode.Width} × {mode.Height}",
                Width = mode.Width, Height = mode.Height
            }).Where(profile => profile.IsValid).ToArray();
        Write(imported);
        return imported;
    }

    internal void Write(IEnumerable<ResolutionProfile> profiles)
    {
        Directory.CreateDirectory(_directory);
        var temporary = Path.Combine(_directory, $"resolution-profiles-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(profiles));
            File.Move(temporary, ProfilePath, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private sealed record LegacyResolution(int Width, int Height);
}
