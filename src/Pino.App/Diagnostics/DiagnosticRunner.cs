using System.Windows.Threading;
using Pino.Core;
using Pino.App.Platform;

namespace Pino.App.Diagnostics;

/// <summary>Só observa e registra: eventos do sistema, configuração de tela e ícones que mudaram. Nunca move nada.</summary>
internal sealed class DiagnosticRunner
{
    private readonly IDesktopIcons _icons;
    private readonly IDisplayReader _display;
    private readonly DiagnosticLog _log;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private IReadOnlyList<IconPosition> _last = Array.Empty<IconPosition>();
    private DisplayConfig? _lastDisplay;

    public DiagnosticRunner(IDesktopIcons icons, IDisplayReader display, DiagnosticLog log, SystemEvents events)
    {
        _icons = icons;
        _display = display;
        _log = log;
        events.Changed += kind =>
        {
            _log.Write("evento", kind);
            LogDisplay(force: true);
        };
        _timer.Tick += (_, _) => Poll();
    }

    public void Start()
    {
        _log.Write("inicio", $"Pino {typeof(DiagnosticRunner).Assembly.GetName().Version} | uptime {TimeSpan.FromMilliseconds(Environment.TickCount64):hh\\:mm\\:ss}");
        LogDisplay(force: true);
        _last = _icons.Read();
        _log.Write("icones", $"{_last.Count} ícones lidos");
        foreach (var i in _last) _log.Write("icone", $"{i.DisplayName} ({i.X},{i.Y})");
        _timer.Start();
    }

    private void Poll()
    {
        LogDisplay(force: false);
        var now = _icons.Read();
        if (now.Count == 0 && _last.Count > 0)
        {
            _log.Write("icones", "área de trabalho indisponível (0 ícones)");
            _last = now;
            return;
        }
        foreach (var line in DiagnosticLog.DescribeChanges(_last, now)) _log.Write("mudou", line);
        _last = now;
    }

    private void LogDisplay(bool force)
    {
        var d = _display.Current();
        if (force || _lastDisplay is null || !_lastDisplay.Matches(d))
            _log.Write("tela", DiagnosticLog.Describe(d));
        _lastDisplay = d;
    }
}
