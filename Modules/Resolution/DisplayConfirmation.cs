using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;

namespace RncsProject.Modules.Resolution;

internal static class DisplayConfirmation
{
    internal static bool Keep(Window owner, WindowsDisplay.Size size, uint rate)
    {
        var dialog = new Window
        {
            Owner = owner, Title = "Confirmer la résolution",
            WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
            SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Topmost = true
        };
        var heading = new TextBlock
        {
            Text = dialog.Title, FontSize = 17, FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)owner.FindResource("AccentBrush"), Margin = new(0, 0, 0, 10)
        };
        var description = new TextBlock
        {
            Foreground = (Brush)owner.FindResource("TextBrush"), Text = $"Conserver {size} à {rate} Hz ?",
            FontSize = 14, Margin = new(0, 0, 0, 5)
        };
        var countdown = new TextBlock { Style = (Style)owner.FindResource("BodyText") };
        var cancel = new Button
        {
            Content = "Revenir", IsCancel = true, Style = (Style)owner.FindResource("QuietButtonStyle"),
            MinWidth = 94, Margin = new(0, 0, 8, 0)
        };
        var keep = new Button
        {
            Content = "Conserver", Style = (Style)owner.FindResource("ActionButtonStyle"), MinWidth = 94
        };
        keep.Click += (_, _) => dialog.DialogResult = true;
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new(0, 18, 0, 0)
        };
        actions.Children.Add(cancel);
        actions.Children.Add(keep);
        var content = new StackPanel();
        content.Children.Add(heading);
        content.Children.Add(description);
        content.Children.Add(countdown);
        content.Children.Add(actions);
        dialog.Content = new Border
        {
            Style = (Style)owner.FindResource("CardStyle"), MinWidth = 330, Child = content
        };
        var clock = Stopwatch.StartNew();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        void Update()
        {
            var seconds = 15 - (int)clock.Elapsed.TotalSeconds;
            if (seconds <= 0) dialog.DialogResult = false;
            else countdown.Text = $"Retour automatique dans {seconds} s.";
        }
        timer.Tick += (_, _) => Update();
        dialog.ContentRendered += (_, _) => cancel.Focus();
        Update();
        timer.Start();
        try { return dialog.ShowDialog() == true; }
        finally { timer.Stop(); }
    }
}
