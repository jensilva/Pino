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
    private bool _ticking;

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
            Safe(_ui.Reposition);
            Tick();
        };
        _timer.Tick += (_, _) =>
        {
            // Resolução/escala mudou sem avisar (monitor reiniciado): o botão volta pro canto sozinho.
            Safe(_ui.Reposition);
            Tick();
        };
        _log = log;
    }

    public void Start()
    {
        _engine.Start();
        _engine.Tick();
        _timer.Start();
    }

    /// <summary>Mostra o botão de novo (o atalho foi aberto com o Pino já rodando).</summary>
    public void Summon() => Safe(_ui.Summon);

    /// <summary>
    /// Uma chamada ao Explorer pode processar mensagens enquanto espera; sem esta trava, um evento no meio
    /// disparava outro Tick, que descartava a conexão usada pelo primeiro (NullReferenceException no log).
    /// </summary>
    private void Tick()
    {
        if (_ticking) return;
        _ticking = true;
        try { Safe(_engine.Tick); }
        finally { _ticking = false; }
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
