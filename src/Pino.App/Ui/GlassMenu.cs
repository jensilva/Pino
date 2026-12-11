using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace Pino.App.Ui;

/// <summary>Painel do menu dropdown, no mesmo vidro do botão.</summary>
internal sealed class GlassMenu : Border
{
    public sealed record Item(string IconKey, string Text, Action OnClick, bool Enabled = true, bool Submenu = false);

    private readonly StackPanel _list = new();

    public GlassMenu()
    {
        Margin = new Thickness(18, 4, 18, 30); // espaço para a sombra
        Child = BuildPanel();
    }

    private UIElement BuildPanel()
    {
        Brush R(string k) => (Brush)Application.Current.FindResource(k);
        var radius = new CornerRadius(16);
        var grid = new Grid { MinWidth = 236 };
        grid.Children.Add(new Border
        {
            CornerRadius = radius, Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)),
            Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 10, Direction = 270, Opacity = 0.38 },
        });
        // Sem desfoque real por trás do popup: base mais escura para ler sobre qualquer janela.
        grid.Children.Add(new Border { CornerRadius = radius, Background = new SolidColorBrush(Color.FromArgb(0xD9, 0x16, 0x18, 0x1D)) });
        grid.Children.Add(new Border { CornerRadius = radius, Background = R("GlassFill") });
        grid.Children.Add(new Border { CornerRadius = radius, Margin = new Thickness(1), Background = R("GlassSheenTop"), Opacity = 0.6 });
        grid.Children.Add(new Border { CornerRadius = radius, BorderThickness = new Thickness(1), BorderBrush = R("GlassRim") });
        grid.Children.Add(new Border { CornerRadius = new CornerRadius(17), Margin = new Thickness(-1), BorderThickness = new Thickness(1), BorderBrush = R("GlassRing") });
        _list.Margin = new Thickness(6);
        grid.Children.Add(_list);
        return grid;
    }

    public void SetItems(IEnumerable<UIElement> rows)
    {
        _list.Children.Clear();
        foreach (var r in rows) _list.Children.Add(r);
    }

    public static UIElement Row(Item item, double indent = 0)
    {
        var text = (Brush)Application.Current.FindResource("GlassText");
        var row = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10 + indent, 8, 10, 8),
            Background = Brushes.Transparent,
            Cursor = item.Enabled ? Cursors.Hand : Cursors.Arrow,
            Opacity = item.Enabled ? 1 : 0.4,
        };
        var dock = new DockPanel { LastChildFill = true };
        if (item.Submenu)
        {
            var chev = GlassIcon.Create("IconChevronRight", text, 14);
            DockPanel.SetDock(chev, Dock.Right);
            dock.Children.Add(chev);
        }
        var icon = GlassIcon.Create(item.IconKey, text, 16);
        icon.Margin = new Thickness(0, 0, 10, 0);
        DockPanel.SetDock(icon, Dock.Left);
        dock.Children.Add(icon);
        dock.Children.Add(new TextBlock
        {
            Text = item.Text, Foreground = text, FontSize = 14, FontWeight = FontWeights.Medium,
            FontFamily = (FontFamily)Application.Current.FindResource("GlassFont"),
            VerticalAlignment = VerticalAlignment.Center,
        });
        row.Child = dock;

        if (item.Enabled)
        {
            var hover = new SolidColorBrush(Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF));
            row.MouseEnter += (_, _) => row.Background = hover;
            row.MouseLeave += (_, _) => row.Background = Brushes.Transparent;
            row.MouseLeftButtonUp += (_, e) => { e.Handled = true; item.OnClick(); };
        }
        return row;
    }

    public static UIElement Separator() => new Border
    {
        Height = 1, Margin = new Thickness(10, 4, 10, 4),
        Background = new SolidColorBrush(Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF)),
    };

    public static string FormatDate(DateTimeOffset when) =>
        when.ToLocalTime().ToString("dd/MM 'às' HH:mm", CultureInfo.InvariantCulture);
}
