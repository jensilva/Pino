using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

namespace Pino.App.Ui;

/// <summary>Ícone de traço desenhado num quadro 24x24 (como o SVG do artifact) e escalado para <paramref name="size"/>.</summary>
internal static class GlassIcon
{
    public static FrameworkElement Create(string key, Brush stroke, double size = 17, double thickness = 2.2)
    {
        var path = new Path
        {
            Data = (Geometry)Application.Current.FindResource(key),
            Stroke = stroke,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
        };
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(path);
        return new Viewbox { Width = size, Height = size, Child = canvas, VerticalAlignment = VerticalAlignment.Center };
    }
}
