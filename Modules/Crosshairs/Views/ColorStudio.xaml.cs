using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using RncsProject.Modules.Crosshairs.ViewModels;

namespace RncsProject.Modules.Crosshairs.Views;

public partial class ColorStudio : UserControl
{
    private double hue, saturation, value;
    private bool ringDrag;
    private Color selectedColor;
    public ColorStudio() => InitializeComponent();

    private static Color Hsv(double h, double s, double v)
    {
        byte Channel(int offset)
        {
            double k = (offset + h / 60) % 6;
            return (byte)Math.Round(255 * v * (1 - s * Math.Clamp(Math.Min(k, 4-k), 0, 1)));
        }
        return Color.FromRgb(Channel(5), Channel(3), Channel(1));
    }

    private void Open(object sender, RoutedEventArgs e)
    {
        if (DataContext is not CrosshairEditorViewModel vm) return;
        if (Ring.Children.Count == 0)
        {
            for (int i=0; i<360; i++)
            {
                double angle = (i-120)*Math.PI/180;
                var line = new Line { X1=75+62*Math.Cos(angle), Y1=75+62*Math.Sin(angle),
                    X2=75+74*Math.Cos(angle), Y2=75+74*Math.Sin(angle),
                    StrokeThickness=2, Stroke=new SolidColorBrush(Hsv(i,1,1)) };
                Ring.Children.Add(line);
            }
        }

        SetColor(Color.FromRgb((byte)vm.Red,(byte)vm.Green,(byte)vm.Blue), updateViseur: false);
        ((RadioButton)Effects.Children[Math.Clamp(vm.Configuration.ColorEffect,0,3)]).IsChecked=true;
    }

    private string Current => $"#{selectedColor.R:X2}{selectedColor.G:X2}{selectedColor.B:X2}";

    private void SetColor(Color color, bool fromWheel=false, bool updateViseur=true)
    {
        selectedColor = color;
        if(!fromWheel)
        {
            var c=System.Drawing.Color.FromArgb(color.R,color.G,color.B);
            if(c.GetSaturation()>0) hue=c.GetHue();
            double max=Math.Max(color.R,Math.Max(color.G,color.B));
            value=max/255;
            saturation=max==0?0:1-Math.Min(color.R,Math.Min(color.G,color.B))/max;
        }
        Square.Fill=new SolidColorBrush(Hsv(hue,1,1));
        Canvas.SetLeft(Marker,31+88*saturation-5);
        Canvas.SetTop(Marker,31+88*(1-value)-5);
        if (updateViseur && DataContext is CrosshairEditorViewModel editor)
        {
            editor.Configuration.Brightness = 100;
            editor.Configuration.Contrast = 50;
            editor.Configuration.ColorEffect = 0;
            ((RadioButton)Effects.Children[0]).IsChecked = true;
            editor.Color = Current;
        }
    }
    private void Down(object sender,MouseButtonEventArgs e)
    {
        var p=e.GetPosition(Wheel);
        double radius=(p-new Point(75,75)).Length;
        ringDrag=radius>=61 && radius<=75;
        if(!ringDrag && !new Rect(31,31,88,88).Contains(p)) return;
        Wheel.CaptureMouse(); Pick(p);
    }
    private void Move(object sender,MouseEventArgs e){if(Wheel.IsMouseCaptured) Pick(e.GetPosition(Wheel));}
    private void Up(object sender,MouseButtonEventArgs e){Wheel.ReleaseMouseCapture();}
    private void Pick(Point p)
    {
        if(ringDrag) { hue=(Math.Atan2(p.Y-75,p.X-75)*180/Math.PI+480)%360; if(saturation == 0) saturation=1; if(value == 0) value=1; }
        else { saturation=Math.Clamp((p.X-31)/88,0,1);value=1-Math.Clamp((p.Y-31)/88,0,1); }
        SetColor(Hsv(hue,saturation,value),true);
    }
    private void Reset(object sender,RoutedEventArgs e)
    { SetColor(Colors.White);((RadioButton)Effects.Children[0]).IsChecked=true; }
    private void Apply(object sender,RoutedEventArgs e)
    {
        if(DataContext is not CrosshairEditorViewModel vm) return;
        vm.Configuration.Brightness=100;
        vm.Configuration.Contrast=50;
        vm.Configuration.ColorEffect=Effects.Children.OfType<RadioButton>().ToList().FindIndex(x=>x.IsChecked==true);
        vm.Color=Current;
    }
}