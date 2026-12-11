using System.Windows;
using System.IO;

namespace RncsProject;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var window = new MainWindow();
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            var logPath = Path.Combine(AppContext.BaseDirectory, "startup-error.log");
            File.WriteAllText(logPath, ex.ToString());
            MessageBox.Show($"RNCS Project n'a pas pu démarrer. Détails : {logPath}\n\n{ex.Message}",
                "Erreur de démarrage", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
    protected override void OnExit(ExitEventArgs e)
    {
        ViewModels.DesktopColorFilter.Restore();
        base.OnExit(e);
    }
}

