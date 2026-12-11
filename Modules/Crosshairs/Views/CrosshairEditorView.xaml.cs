using System.Windows;
using System.Windows.Controls;
using RncsProject.Modules.Crosshairs.ViewModels;

namespace RncsProject.Modules.Crosshairs.Views;

public partial class CrosshairEditorView : UserControl
{
    public CrosshairEditorView() => InitializeComponent();

    private CrosshairEditorViewModel Editor => (CrosshairEditorViewModel)DataContext;
    private Models.CrosshairConfiguration? Selected => Profiles.SelectedItem as Models.CrosshairConfiguration;

    private void NewProfile_Click(object sender, RoutedEventArgs e)
    {
        int number = 1;
        while (Editor.SavedCrosshairs.Any(p => p.Name == $"Profil {number}")) number++;
        Profiles.SelectedItem = Editor.StoreNamedProfile(Editor.Configuration, $"Profil {number}", true);
    }

    private void LoadProfile_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is { } profile) Editor.LoadCommand.Execute(profile);
    }

    private void RenameProfile_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } profile) return;
        var name = Microsoft.VisualBasic.Interaction.InputBox("Nom du profil", "Renommer le profil", profile.Name).Trim();
        if (name.Length > 0) Profiles.SelectedItem = Editor.StoreNamedProfile(profile, name, false) ?? profile;
    }

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is { } profile)
            Editor.DeleteCommand.Execute(profile);
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.ContextMenu is not { } menu) return;
        menu.DataContext = Editor;
        menu.PlacementTarget = button;
        menu.IsOpen = true;
    }
    private void Overlay_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is CrosshairEditorViewModel editor)
            (editor.IsOverlayActive ? editor.DeactivateCommand : editor.ActivateCommand).Execute(null);
    }

    private void Monitor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.ContextMenu is not { } menu) return;
        menu.Items.Clear();
        foreach (var monitor in Editor.Monitors)
        {
            var item = new MenuItem
            {
                Header = monitor.DisplayLabel,
                IsCheckable = true,
                IsChecked = monitor == Editor.SelectedMonitor,
                Foreground = System.Windows.Media.Brushes.White
            };
            item.Click += (_, _) => Editor.SelectedMonitor = monitor;
            menu.Items.Add(item);
        }
        if (menu.Items.Count == 0)
            menu.Items.Add(new MenuItem { Header = "Aucun écran actif détecté", IsEnabled = false });
        menu.PlacementTarget = button;
        menu.IsOpen = true;
    }
}
