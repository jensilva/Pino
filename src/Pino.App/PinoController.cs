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
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };

    public PinoController(PinoEngine engine, GlassButtonWindow ui, SystemEvents events, Action exit, DiagnosticLog? log)
    {
        _engine = engine;
        _ui = ui;
        _events = events;

        _engine.StatusChanged += (status, savedAt) => _ui.Show(status, savedAt);
        _engine.Flash += _ui.Flash;
        _ui.HistoryProvider = _engine.History;
        _ui.ToggleLockRequested += _engine.ToggleLock;
        _ui.RestoreNowRequested += _engine.RestoreNow;
        _ui.HistoryRequested += _engine.UseHistory;
        _ui.ExitRequested += exit;
        _events.Changed += kind =>
        {
            log?.Write("evento", kind);
            _engine.Tick();
        };
        _timer.Tick += (_, _) => _engine.Tick();
    }

    public void Start()
    {
        _engine.Start();
        _engine.Tick();
        _timer.Start();
    }

    public void Dispose()
    {
        _timer.Stop();
        _events.Dispose();
    }
}
