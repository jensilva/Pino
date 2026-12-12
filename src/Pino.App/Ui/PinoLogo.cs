using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Pino.App.Ui;

/// <summary>Logo oficial (v6): três quadrados em L e o alfinete inclinado, no quadro 120x120 do SVG.</summary>
internal static class PinoLogo
{
    public static FrameworkElement Create(Brush brush, double size)
    {
        var canvas = new Canvas { Width = 120, Height = 120 };
        foreach (var (x, y) in new[] { (23, 23), (23, 67), (67, 67) })
        {
            var r = new Rectangle { Width = 30, Height = 30, RadiusX = 7, RadiusY = 7, Stroke = brush, StrokeThickness = 6 };
            Canvas.SetLeft(r, x);
            Canvas.SetTop(r, y);
            canvas.Children.Add(r);
        }

        var pin = new Canvas();
        var head = new Rectangle { Width = 34, Height = 32, RadiusX = 11, RadiusY = 11, Fill = brush };
        Canvas.SetLeft(head, 43); Canvas.SetTop(head, 10);
        var collar = new Rectangle { Width = 58, Height = 10, RadiusX = 5, RadiusY = 5, Fill = brush };
        Canvas.SetLeft(collar, 31); Canvas.SetTop(collar, 46);
        var needle = new Line { X1 = 60, Y1 = 60, X2 = 60, Y2 = 100, Stroke = brush, StrokeThickness = 6,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        pin.Children.Add(head);
        pin.Children.Add(collar);
        pin.Children.Add(needle);
        // SVG: translate(86 38) rotate(45) scale(.66) translate(-60 -56) — aplicado da direita para a esquerda.
        var t = new TransformGroup();
        t.Children.Add(new TranslateTransform(-60, -56));
        t.Children.Add(new ScaleTransform(0.66, 0.66));
        t.Children.Add(new RotateTransform(45));
        t.Children.Add(new TranslateTransform(86, 38));
        pin.RenderTransform = t;
        canvas.Children.Add(pin);

        return new Viewbox { Width = size, Height = size, Child = canvas, VerticalAlignment = VerticalAlignment.Center };
    }
}
