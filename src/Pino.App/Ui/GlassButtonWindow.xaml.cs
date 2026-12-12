using System.Globalization;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Pino.Core;

namespace Pino.App.Ui;

public partial class GlassButtonWindow : Window
{
    private const double EdgeRight = 16;
    private const double EdgeTop = 12;
    private const double RestOpacity = 0.7;
    private static readonly Duration Spring = TimeSpan.FromMilliseconds(220);

    private readonly DispatcherTimer _flashTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private GuardianStatus _status = GuardianStatus.FirstRun;
    private DateTimeOffset? _savedAt;
    private bool _flashing;
    private bool _hover;
    private bool _historyOpen;

    public event Action? ToggleLockRequested;
    public event Action? RestoreNowRequested;
    public event Action<int>? HistoryRequested;
    public event Action? ExitRequested;

    public Func<IReadOnlyList<SavedLayout>> HistoryProvider { get; set; } = () => Array.Empty<SavedLayout>();

    public GlassButtonWindow()
    {
        InitializeComponent();
        DesktopLevelWindow.Attach(this);
        Menu.Placement = PlacementMode.Custom;
        Menu.CustomPopupPlacementCallback = (popup, target, _) =>
            new[] { new CustomPopupPlacement(new Point(target.Width - popup.Width + 14, target.Height + 4), PopupPrimaryAxis.Horizontal) };
        SizeChanged += (_, _) => PlaceTopRight();
        SystemParameters.StaticPropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SystemParameters.WorkArea)) PlaceTopRight();
        };
        _flashTimer.Tick += (_, _) =>
        {
            _flashTimer.Stop();
            _flashing = false;
            Render();
            if (!_hover) Animate(Glow, OpacityProperty, 0);
        };
        Closing += (_, e) => e.Cancel = !AllowClose; // Alt+F4 não deixa o app sem botão
        LogoHost.Content = PinoLogo.Create((Brush)FindResource("UiText"), 18);
        Render();
    }

    /// <summary>Só "Sair" (ou o fim do app) fecha a janela.</summary>
    public bool AllowClose { get; set; }

    public void Show(GuardianStatus status, DateTimeOffset? savedAt)
    {
        _status = status;
        _savedAt = savedAt;
        if (!IsVisible) Show();
        if (!_flashing) Render();
        UpdateCaption();
    }

    /// <summary>Mensagem curta por 3 s ("Gravado", "Restaurado", erros).</summary>
    public void Flash(string text)
    {
        _flashing = true;
        var ok = text is "Gravado" or "Restaurado";
        SetVisual(ok ? "IconCheck" : "IconAlert", text, chevron: false);
        Animate(Glow, OpacityProperty, 0.9);
        Animate(Pill, OpacityProperty, 1);
        _flashTimer.Stop();
        _flashTimer.Start();
    }

    private void Render()
    {
        // Textos curtos: o logo já diz o que é; o estado vai no ícone + uma palavra.
        var (icon, text) = _status switch
        {
            GuardianStatus.FirstRun => (null, "Travar"),
            GuardianStatus.Unlocked => ("IconUnlock", "Destravado"),
            GuardianStatus.Locked => ("IconLock", "Travado"),
            GuardianStatus.WaitingDisplay => ("IconAlert", "Resolução diferente"),
            GuardianStatus.GaveUp => ("IconAlert", "Não consegui restaurar"),
            _ => ("IconLock", "Travado"),
        };
        SetVisual(icon, text, chevron: true);
        Animate(Pill, OpacityProperty, _hover || Menu.IsOpen ? 1 : RestOpacity);
    }

    private void SetVisual(string? iconKey, string text, bool chevron)
    {
        var brush = (Brush)FindResource("UiText");
        IconHost.Content = iconKey is null ? null : GlassIcon.Create(iconKey, brush, 15);
        IconHost.Visibility = iconKey is null ? Visibility.Collapsed : Visibility.Visible;
        ChevronHost.Content = chevron ? GlassIcon.Create("IconChevron", brush, 12) : null;
        Label.Text = text;
    }

    private void UpdateCaption() =>
        Caption.Text = _savedAt is { } at
            ? "Salvo às " + at.ToLocalTime().ToString("HH:mm 'de' dd/MM", CultureInfo.InvariantCulture)
            : string.Empty;

    private void PlaceTopRight()
    {
        var wa = SystemParameters.WorkArea; // monitor principal, em DIPs
        var margin = ((FrameworkElement)base.Content).Margin;
        Left = wa.Right - ActualWidth + margin.Right - EdgeRight;
        Top = wa.Top - margin.Top + EdgeTop;
    }

    // ---- interação ----

    private void Pill_MouseEnter(object sender, MouseEventArgs e)
    {
        _hover = true;
        Animate(PillScale, ScaleTransform.ScaleXProperty, 1.03, spring: true);
        Animate(PillScale, ScaleTransform.ScaleYProperty, 1.03, spring: true);
        Animate(Pill, OpacityProperty, 1);
        Animate(Caption, OpacityProperty, Caption.Text.Length > 0 ? 1 : 0);
        Animate(Glow, OpacityProperty, 0.9);
        Outline.Background = (Brush)FindResource("OutlineFillHover");
    }

    private void Pill_MouseLeave(object sender, MouseEventArgs e)
    {
        _hover = false;
        Animate(PillScale, ScaleTransform.ScaleXProperty, 1, spring: true);
        Animate(PillScale, ScaleTransform.ScaleYProperty, 1, spring: true);
        if (!Menu.IsOpen && !_flashing) Animate(Pill, OpacityProperty, RestOpacity);
        Animate(Caption, OpacityProperty, 0);
        if (!_flashing) Animate(Glow, OpacityProperty, 0);
        Outline.Background = (Brush)FindResource("OutlineFill");
    }

    private void Pill_MouseDown(object sender, MouseButtonEventArgs e)
    {
        Animate(PillScale, ScaleTransform.ScaleXProperty, 0.97);
        Animate(PillScale, ScaleTransform.ScaleYProperty, 0.97);
    }

    private void Pill_MouseUp(object sender, MouseButtonEventArgs e)
    {
        var s = _hover ? 1.03 : 1;
        Animate(PillScale, ScaleTransform.ScaleXProperty, s, spring: true);
        Animate(PillScale, ScaleTransform.ScaleYProperty, s, spring: true);
        if (Menu.IsOpen) { Menu.IsOpen = false; return; }
        _historyOpen = false;
        BuildMenu();
        Menu.IsOpen = true;
    }

    private void Menu_Closed(object? sender, EventArgs e)
    {
        if (!_hover && !_flashing) Animate(Pill, OpacityProperty, RestOpacity);
    }

    private void BuildMenu()
    {
        var panel = new GlassMenu();
        panel.KeyDown += (_, e) => { if (e.Key == Key.Escape) Menu.IsOpen = false; };
        var locked = _status is GuardianStatus.Locked or GuardianStatus.WaitingDisplay or GuardianStatus.GaveUp;
        var hasLayout = _status != GuardianStatus.FirstRun;
        var history = HistoryProvider();

        var rows = new List<UIElement>
        {
            GlassMenu.Row(new(locked ? "IconUnlock" : "IconLock", locked ? "Destravar" : "Travar",
                () => Do(ToggleLockRequested))),
            GlassMenu.Row(new("IconRestore", "Restaurar agora", () => Do(RestoreNowRequested), Enabled: hasLayout)),
            GlassMenu.Row(new("IconHistory", "Layout anterior", () => { _historyOpen = !_historyOpen; BuildMenu(); },
                Enabled: history.Count > 0, Submenu: true)),
        };
        if (_historyOpen)
        {
            for (var i = 0; i < history.Count; i++)
            {
                var index = i;
                rows.Add(GlassMenu.Row(new("IconChevronRight", GlassMenu.FormatDate(history[i].SavedAt),
                    () => { Menu.IsOpen = false; HistoryRequested?.Invoke(index); }), indent: 18));
            }
        }
        rows.Add(GlassMenu.Separator());
        rows.Add(GlassMenu.Row(new("IconClose", "Sair", () => Do(ExitRequested))));
        panel.SetItems(rows);
        Menu.Child = panel;
    }

    private void Do(Action? action)
    {
        Menu.IsOpen = false;
        action?.Invoke();
    }

    private static void Animate(UIElement target, DependencyProperty prop, double to, bool spring = false) =>
        target.BeginAnimation(prop, Make(to, spring));

    private static void Animate(Animatable target, DependencyProperty prop, double to, bool spring = false) =>
        target.BeginAnimation(prop, Make(to, spring));

    private static DoubleAnimation Make(double to, bool spring) => new(to, Spring)
    {
        EasingFunction = spring ? new BackEase { Amplitude = 0.5, EasingMode = EasingMode.EaseOut } : new QuadraticEase(),
    };
}
