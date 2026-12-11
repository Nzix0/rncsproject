using System.Collections.ObjectModel;
using System.Text.Json;
using System.IO;
using RncsProject.Modules.Crosshairs.Models;

namespace RncsProject.Modules.Crosshairs.Services;

public sealed class CrosshairStorageService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, MaxDepth = 16 };
    public string DirectoryPath { get; }
    public IReadOnlyList<string> LoadWarnings { get; private set; } = [];
    public CrosshairStorageService(string? directoryPath = null)
    {
        DirectoryPath = string.IsNullOrWhiteSpace(directoryPath)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RncsProject", "Crosshairs")
            : Path.GetFullPath(directoryPath);
        Directory.CreateDirectory(DirectoryPath);
    }
    public ObservableCollection<CrosshairConfiguration> LoadAll()
    {
        var result = new ObservableCollection<CrosshairConfiguration>();
        var warnings = new List<string>();
        IEnumerable<string> files;
        try { files = Directory.EnumerateFiles(DirectoryPath, "*.json").ToArray(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { LoadWarnings = [$"Dossier inaccessible : {ex.Message}"]; return result; }
        foreach (var file in files)
        {
            try
            {
                var info = new FileInfo(file);
                if (info.Length > 256_000) { warnings.Add($"{info.Name} ignoré : fichier supérieur à 256 Ko."); continue; }
                var item = JsonSerializer.Deserialize<CrosshairConfiguration>(File.ReadAllText(file), Options);
                if (item?.IsValid() == true) result.Add(item);
                else warnings.Add($"{info.Name} ignoré : configuration invalide.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
            { warnings.Add($"{Path.GetFileName(file)} illisible : {ex.Message}"); }
        }
        LoadWarnings = warnings;
        return result;
    }
    public void Save(CrosshairConfiguration config)
    {
        if (!config.IsValid()) throw new InvalidDataException("La configuration du crosshair est invalide.");
        Directory.CreateDirectory(DirectoryPath);
        var path = Path.Combine(DirectoryPath, $"{config.Id}.json");
        var temp = path + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(config, Options));
            File.Move(temp, path, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    public void Delete(CrosshairConfiguration config)
    {
        var path = Path.Combine(DirectoryPath, $"{config.Id}.json");
        if (File.Exists(path)) File.Delete(path);
    }
    public void SetFavorite(CrosshairConfiguration config) => Save(config);
    public static CrosshairConfiguration? Import(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists) throw new FileNotFoundException("Le fichier à importer est introuvable.", path);
        if (info.Length > 256_000) throw new InvalidDataException("Fichier trop volumineux (maximum 256 Ko).");
        var data = File.ReadAllBytes(path);
        var item = JsonSerializer.Deserialize<CrosshairConfiguration>(data, Options);
        if (item?.IsValid() != true) throw new InvalidDataException("Fichier JSON ou configuration non valide.");
        item.Id = Guid.NewGuid().ToString("N"); return item;
    }
    public static void Export(CrosshairConfiguration item, string path)
    {
        if (!item.IsValid()) throw new InvalidDataException("La configuration du crosshair est invalide.");
        var fullPath = Path.GetFullPath(path);
        var tempPath = fullPath + ".tmp";
        try
        {
            File.WriteAllText(tempPath, JsonSerializer.Serialize(item, Options));
            File.Move(tempPath, fullPath, true);
        }
        finally { if (File.Exists(tempPath)) File.Delete(tempPath); }
    }
}
