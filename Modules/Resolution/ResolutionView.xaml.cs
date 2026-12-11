using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace RncsProject.Modules.Resolution;

public partial class ResolutionView : UserControl
{
    private bool _changing;
    private bool _refreshingScreens;
    private uint[] _screenRates = [60];
    private uint _preferredRate = 60;

    private sealed record DisplayOption(WindowsDisplay.Size? Size, string Label, uint[] Rates)
    {
        internal static DisplayOption Custom { get; } = new(null, "Personnalisée…", []);
        public override string ToString() => Label;
    }

    public ResolutionView()
    {
        InitializeComponent();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        RefreshScreens();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
    }

    private void DisplayChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() =>
    {
        if (IsLoaded) RefreshScreens();
    });

    private void RefreshScreens()
    {
        var selected = (Screens.SelectedItem as WindowsDisplay.Screen)?.Id;
        var screens = WindowsDisplay.Screens();
        _refreshingScreens = true;
        try
        {
            Screens.ItemsSource = screens;
            Screens.SelectedItem = screens.FirstOrDefault(screen => screen.Id == selected) ?? screens.FirstOrDefault();
        }
        finally { _refreshingScreens = false; }
        ShowScreen();
    }

    private void ScreenChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_refreshingScreens) ShowScreen();
    }

    private void ShowScreen()
    {
        if (CurrentDimensions is null || Dimensions is null || Rates is null) return;
        var screen = Screens.SelectedItem as WindowsDisplay.Screen;
        var current = screen is null ? null : WindowsDisplay.Current(screen.Id);
        if (screen is null || current is not { } mode)
        {
            CurrentDimensions.Text = "Indisponible";
            CurrentRate.Text = "";
            _screenRates = [60];
            _preferredRate = 60;
            RefreshModes([], null, default);
            ApplyButton.IsEnabled = ResetButton.IsEnabled = false;
            return;
        }

        var (preferred, signal) = WindowsDisplay.ReadOutput(screen.Id);
        var modes = WindowsDisplay.Modes(screen.Id, mode).Append(mode).ToArray();
        var detectedRates = modes.Select(item => item.Hz).Where(IsSupportedRate).Distinct().Order().ToArray();
        _screenRates = detectedRates.Length > 0 ? detectedRates : [60];
        _preferredRate = IsSupportedRate(mode.Hz) ? mode.Hz : 60;
        RefreshModes(modes, preferred, mode.Dimensions);
        ApplyButton.IsEnabled = true;
        ResetButton.IsEnabled = preferred.HasValue;
        RenderInfo.Text = $"Mode actif : {mode.Dimensions} · {AspectRatio.Label(mode.Width, mode.Height)} · {mode.Hz} Hz";
        var rates = modes.Select(item => item.Hz).Where(rate => rate > 1).Distinct().Order();
        CurrentDimensions.Text = mode.Dimensions.ToString();
        CurrentRate.Text = $"Bureau : {mode.Hz} Hz\nNatif / préféré : {preferred?.ToString() ?? "indisponible"}\n" +
            $"Signal : {signal?.ToString() ?? "indisponible"}\nFréquences Windows : {string.Join(", ", rates)} Hz";
    }

    private void RefreshModes(IEnumerable<WindowsDisplay.Mode> modes, WindowsDisplay.Size? preferred, WindowsDisplay.Size current)
    {
        var previous = Dimensions.SelectedItem as DisplayOption;
        var options = modes.GroupBy(mode => mode.Dimensions)
            .OrderByDescending(group => group.Key.Width)
            .ThenByDescending(group => group.Key.Height)
            .Select(group =>
            {
                var frequencies = group.Select(mode => mode.Hz).Where(IsSupportedRate).Distinct().Order().ToArray();
                var label = $"{group.Key} · {AspectRatio.Label(group.Key.Width, group.Key.Height)}";
                if (group.Key == preferred) label += " · Natif / préféré";
                return new DisplayOption(group.Key, label, frequencies);
            }).Append(DisplayOption.Custom).ToArray();
        var selectedRate = Rates.SelectedItem as uint?;
        Dimensions.ItemsSource = options;
        var previousSize = previous?.Size ?? current;
        Dimensions.SelectedItem = previous == DisplayOption.Custom ? DisplayOption.Custom : FindMode(previousSize);
        RefreshRates(selectedRate);
    }

    private DisplayOption FindMode(WindowsDisplay.Size size) =>
        Dimensions.Items.OfType<DisplayOption>().FirstOrDefault(option => option.Size == size) ?? DisplayOption.Custom;

    private void ResolutionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CustomInputs is not null && Dimensions.SelectedItem is not null)
            CustomInputs.Visibility = ReferenceEquals(Dimensions.SelectedItem, DisplayOption.Custom) ? Visibility.Visible : Visibility.Collapsed;
        RefreshRates(Rates?.SelectedItem as uint?);
    }

    private static bool IsSupportedRate(uint rate) => rate is >= 2 and <= 1000;

    private void RefreshRates(uint? preferred)
    {
        if (Rates is null || Dimensions.SelectedItem is not DisplayOption option) return;
        var rates = option.Rates.Length > 0 ? option.Rates : _screenRates;

        var target = preferred ?? _preferredRate;
        Rates.ItemsSource = rates;
        Rates.SelectedItem = rates.MinBy(rate => Math.Abs((long)rate - target));
    }

    private void ApplyMode(object sender, RoutedEventArgs e)
    {
        var size = (Dimensions.SelectedItem as DisplayOption)?.Size;
        if (!size.HasValue && uint.TryParse(CustomWidth.Text, out var width) &&
            uint.TryParse(CustomHeight.Text, out var height) && width > 0 && height > 0)
            size = new(width, height);

        if (size is not { } target || Rates.SelectedItem is not uint rate)
        {
            Status.Text = "Saisis une largeur et une hauteur valides, puis choisis la fréquence.";
            return;
        }

        Change(target, rate);
    }

    private void ResetMode(object sender, RoutedEventArgs e)
    {
        if (Screens.SelectedItem is not WindowsDisplay.Screen screen ||
            WindowsDisplay.Current(screen.Id) is not { } current ||
            WindowsDisplay.ReadOutput(screen.Id).Preferred is not { } preferred) return;

        var rates = WindowsDisplay.Modes(screen.Id, current)
            .Where(mode => mode.Dimensions == preferred).Select(mode => mode.Hz).ToArray();
        Change(preferred, rates.Length == 0 ? current.Hz : rates.MinBy(rate => Math.Abs((long)rate - current.Hz)));
    }

    private static bool Matches(WindowsDisplay.Mode? actual, WindowsDisplay.Size expected, uint hz) =>
        actual is { } mode && mode.Dimensions == expected && mode.Hz == hz;

    private void Change(WindowsDisplay.Size size, uint rate)
    {
        if (_changing || Screens.SelectedItem is not WindowsDisplay.Screen screen ||
            Window.GetWindow(this) is not { } owner ||
            WindowsDisplay.Current(screen.Id) is not { } before) return;

        if (Matches(before, size, rate))
        {
            Status.Text = $"Ce mode est déjà actif : {size} à {rate} Hz.";
            return;
        }

        var modes = WindowsDisplay.Modes(screen.Id, before);
        var index = Array.FindIndex(modes, mode => Matches(mode, size, rate));
        var requested = WindowsDisplay.WithDimensions(index >= 0 ? modes[index] : before, size, rate);
        var test = WindowsDisplay.TestMode(screen.Id, requested);
        if (test != 0)
        {
            Status.Text = $"Windows ou le pilote refuse {size} à {rate} Hz sur cet écran (code {test}).";
            return;
        }

        _changing = true;
        var switched = false;
        var kept = false;
        var message = string.Empty;
        try
        {
            var result = WindowsDisplay.ApplyMode(screen.Id, requested);
            if (result != 0)
            {
                message = $"Windows n’a pas appliqué le mode demandé (code {result}).";
                return;
            }

            switched = true;
            if (!Matches(WindowsDisplay.Current(screen.Id), size, rate))
            {
                message = "Windows n’a pas confirmé le mode demandé. Retour au mode précédent.";
                return;
            }

            if (!DisplayConfirmation.Keep(owner, size, rate))
            {
                message = "Mode précédent rétabli.";
                return;
            }

            result = WindowsDisplay.ApplyMode(screen.Id, requested, persist: true);
            kept = result == 0 && Matches(WindowsDisplay.Current(screen.Id), size, rate);
            message = kept ? $"Résolution appliquée : {size} à {rate} Hz."
                : $"Windows n’a pas confirmé l’enregistrement du mode (code {result}).";
        }
        finally
        {
            if (switched && !kept)
            {
                var restore = WindowsDisplay.WithDimensions(before, before.Dimensions, before.Hz);
                var result = WindowsDisplay.ApplyMode(screen.Id, restore);
                if (result != 0 || !Matches(WindowsDisplay.Current(screen.Id), before.Dimensions, before.Hz))
                    message = $"Windows n’a pas confirmé le retour au mode précédent (code {result}).";
            }
            _changing = false;
            ShowScreen();
            Status.Text = message;
        }
    }
}
