using System.Windows;
using System.ComponentModel;
using System.Windows.Media.Animation;

namespace RncsProject;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var workArea = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, workArea.Width);
        MinHeight = Math.Min(MinHeight, workArea.Height);
        Width = Math.Min(Width, workArea.Width);
        Height = Math.Min(Height, workArea.Height);
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + (workArea.Height - Height) / 2;
        Loaded += (_, _) =>
        {
            if (DataContext is not ViewModels.MainViewModel viewModel) return;
            viewModel.AttachWindow(this);
            viewModel.PropertyChanged += CurrentPageChanged;
        };
        Closed += (_, _) => (DataContext as ViewModels.MainViewModel)?.Shutdown();
    }

    private void CurrentPageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ViewModels.MainViewModel.CurrentPage)) return;
        (DataContext as ViewModels.MainViewModel)?.ShortcutEditor.CancelShortcutCapture();
        PageHost.Opacity = 0.82;
        PageHost.BeginAnimation(OpacityProperty, new DoubleAnimation(0.82, 1, TimeSpan.FromMilliseconds(140)));
    }
}
