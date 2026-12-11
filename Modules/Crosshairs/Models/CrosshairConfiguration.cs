using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RncsProject.Modules.Crosshairs.Models;

public enum CrosshairStyle
{
    Classic, Dot, CrossDot, Circle, CircleDot, Open, Outlined, X, Minimal, Custom, Thin, Thick, Dynamic,
    Square, SquareOutline, Diamond, Triangle, Star, FourDotCross, CircularReticle, Hexagon, Target
}
public enum CrosshairCategory { Classics, Minimalistes, PointsCentraux, Cercles, Competitifs, Personnalises, Favoris }

public sealed class CrosshairConfiguration : INotifyPropertyChanged
{
    private bool _isFavorite;
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    public void NotifyAppearanceChanged() => OnPropertyChanged(string.Empty);
    public int SchemaVersion { get; set; } = 1;
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Mon crosshair";
    public CrosshairStyle Style { get; set; } = CrosshairStyle.Classic;
    public string Color { get; set; } = "#FFFFFF";
    public int ColorEffect { get; set; }
    public double Brightness { get; set; } = 100;
    public double Contrast { get; set; } = 50;
    public double GlobalScale { get; set; } = 100;
    public double Size { get; set; } = 12;
    public double Thickness { get; set; } = 2;
    public double Gap { get; set; } = 5;
    public double Opacity { get; set; } = 100;
    public bool OutlineEnabled { get; set; }
    public string OutlineColor { get; set; } = "#000000";
    public double OutlineThickness { get; set; } = 1;
    public bool CenterDotEnabled { get; set; }
    public double CenterDotSize { get; set; } = 3;
    public string CenterDotColor { get; set; } = "#FFFFFF";
    public double CenterDotOpacity { get; set; } = 100;
    public double Rotation { get; set; }
    public bool OuterCircleEnabled { get; set; }
    public double OuterCircleSize { get; set; } = 20;
    public bool HorizontalOnly { get; set; }
    public bool VerticalOnly { get; set; }
    public bool TopEnabled { get; set; } = true;
    public bool BottomEnabled { get; set; } = true;
    public bool LeftEnabled { get; set; } = true;
    public bool RightEnabled { get; set; } = true;
    public bool IsFavorite { get => _isFavorite; set { if (_isFavorite == value) return; _isFavorite = value; OnPropertyChanged(); } }
    public string Category { get; set; } = "Classiques";

    public CrosshairConfiguration Clone() => System.Text.Json.JsonSerializer.Deserialize<CrosshairConfiguration>(System.Text.Json.JsonSerializer.Serialize(this))!;
    public bool IsValid() => SchemaVersion == 1 && !string.IsNullOrWhiteSpace(Id) && Id.Length <= 80 && Id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
        && !string.IsNullOrWhiteSpace(Name) && Name.Length <= 80 && Enum.IsDefined(Style)
        && TryColor(Color) && TryColor(OutlineColor) && TryColor(CenterDotColor)
        && ColorEffect is >= 0 and <= 3 && Brightness is >= 0 and <= 100 && Contrast is >= 0 and <= 100 && GlobalScale is >= 25 and <= 200 && Size is >= 1 and <= 100 && Thickness is >= 1 and <= 20 && Gap is >= 0 and <= 50 && Opacity is >= 0 and <= 100
        && OutlineThickness is >= 0 and <= 10 && CenterDotSize is >= 0 and <= 20 && CenterDotOpacity is >= 0 and <= 100
        && OuterCircleSize is >= 1 and <= 150 && Rotation is >= -360 and <= 360 && (Category?.Length ?? 0) <= 40;
    public static bool TryColor(string? value)
    {
        try { return System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty) is System.Windows.Media.Color; }
        catch (FormatException) { return false; }
        catch (ArgumentException) { return false; }
    }
}
