using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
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
        SizeChanged += (_, _) => Reposition();
        SourceInitialized += (_, _) => Reposition();
        SystemParameters.StaticPropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SystemParameters.WorkArea)) Reposition();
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
        var ok = text is "Gravado" or "Restaurado" or "Estou aqui";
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

    /// <summary>
    /// Põe o botão no canto superior direito do monitor principal, em pixels reais (Win32).
    /// Não usa SystemParameters.WorkArea: o WPF converte essa área com o DPI de quando o app abriu,
    /// e se o boot começou em 640x480 a 100% e o G7 voltou depois a 150%, o botão ia parar fora da tela.
    /// </summary>
    public void Reposition()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;
        var monitor = MonitorFromPoint(new POINT(), MONITOR_DEFAULTTOPRIMARY);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(monitor, ref info) || !GetWindowRect(hwnd, out var now)) return;

        var scale = GetDpiForWindow(hwnd) / 96.0;
        if (scale <= 0) scale = 1;
        var margin = ((FrameworkElement)base.Content).Margin;
        var x = info.rcWork.Right - (now.Right - now.Left) + (int)Math.Round((margin.Right - EdgeRight) * scale);
        var y = info.rcWork.Top + (int)Math.Round((EdgeTop - margin.Top) * scale);
        if (x == now.Left && y == now.Top) return;
        SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    }

    /// <summary>Clique no atalho com o Pino já aberto: garante que o botão está visível e acena.</summary>
    public void Summon()
    {
        if (!IsVisible) Show();
        Reposition();
        Flash("Estou aqui");
    }

    private const uint MONITOR_DEFAULTTOPRIMARY = 1;
    private const uint SWP_NOSIZE = 0x0001, SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010;

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }

    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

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
