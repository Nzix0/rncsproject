using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RncsProject.Views;

public partial class TopBar : UserControl
{
    public TopBar() => InitializeComponent();

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var window = Window.GetWindow(this);
        if (window is not null && e.ClickCount == 1 && e.LeftButton == MouseButtonState.Pressed)
            window.DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => Window.GetWindow(this)!.WindowState = WindowState.Minimized;
    private void Close_Click(object sender, RoutedEventArgs e) => Window.GetWindow(this)!.Close();
}
