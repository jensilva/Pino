using System.Windows.Threading;
using Pino.App.Platform;
using Pino.App.Ui;
using Pino.Core;

namespace Pino.App;

/// <summary>Liga o motor (Core) ao botão de vidro, ao timer e aos eventos do Windows.</summary>
internal sealed class PinoController : IDisposable
{
    private readonly PinoEngine _engine;
    private readonly GlassButtonWindow _ui;
    private readonly SystemEvents _events;
    private DiagnosticLog? _log;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };

    public PinoController(PinoEngine engine, GlassButtonWindow ui, SystemEvents events, Action exit, DiagnosticLog? log)
    {
        _engine = engine;
        _ui = ui;
        _events = events;

        _engine.StatusChanged += (status, savedAt) => _ui.Show(status, savedAt);
        _engine.Flash += _ui.Flash;
        _ui.HistoryProvider = _engine.History;
        _ui.ToggleLockRequested += () => { log?.Write("clique", "travar/destravar"); Safe(_engine.ToggleLock); };
        _ui.RestoreNowRequested += () => Safe(_engine.RestoreNow);
        _ui.HistoryRequested += i => Safe(() => _engine.UseHistory(i));
        _ui.ExitRequested += exit;
        _events.Changed += kind =>
        {
            log?.Write("evento", kind);
            Safe(_engine.Tick);
        };
        _timer.Tick += (_, _) => Safe(_engine.Tick);
        _log = log;
    }

    public void Start()
    {
        _engine.Start();
        _log?.Write("tela", DiagnosticLog.Describe(new Shell.Win32DisplayReader().Current()));
        _engine.Tick();
        _timer.Start();
    }

    /// <summary>App em segundo plano: uma falha vira linha de log, nunca um fechamento silencioso.</summary>
    private void Safe(Action action)
    {
        try { action(); }
        catch (Exception ex) { ErrorLog.Write(ex); _log?.Write("erro", ex.Message); }
    }

    public void Dispose()
    {
        _timer.Stop();
        _events.Dispose();
    }
}
