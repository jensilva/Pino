namespace Pino.Core;

/// <summary>
/// Junta leitura do desktop, Guardian e persistência. A UI só chama estes métodos e
/// escuta <see cref="StatusChanged"/> e <see cref="Flash"/>.
/// </summary>
public sealed class PinoEngine
{
    private readonly IDesktopIcons _icons;
    private readonly IDisplayReader _display;
    private readonly LayoutStore _store;
    private readonly Guardian _guardian;
    private readonly Func<DateTimeOffset> _now;
    private readonly DiagnosticLog? _log;
    private GuardianStatus? _lastStatus;
    private DateTimeOffset? _lastSavedAt;

    public event Action<GuardianStatus, DateTimeOffset?>? StatusChanged;
    public event Action<string>? Flash;

    public PinoEngine(IDesktopIcons icons, IDisplayReader display, LayoutStore store, Guardian guardian,
        Func<DateTimeOffset>? now = null, DiagnosticLog? log = null)
    {
        _icons = icons;
        _display = display;
        _store = store;
        _guardian = guardian;
        _now = now ?? (() => DateTimeOffset.Now);
        _log = log;
    }

    public GuardianStatus Status => _guardian.Status;
    public DateTimeOffset? SavedAt => _guardian.Layout?.SavedAt;

    public void Start()
    {
        var state = _store.LoadState();
        _guardian.Load(_store.LoadCurrent(), state.Locked);
        _log?.Write("inicio", $"status {_guardian.Status}");
        Publish(force: true);
    }

    /// <summary>Chamado pelo timer (2 s) e por eventos do sistema.</summary>
    public void Tick()
    {
        var icons = _icons.Read();
        if (icons.Count == 0) return; // área de trabalho indisponível (Explorer reiniciando)

        var decision = _guardian.Evaluate(_now(), _display.Current(), icons);
        if (decision is Guardian.Restore restore)
        {
            _icons.Apply(restore.Moves);
            _log?.Write("restaurou", string.Join(", ", restore.Moves.Select(m => $"{m.Id} -> ({m.X},{m.Y})")));
            Flash?.Invoke("Restaurado");
        }
        Publish();
    }

    public void ToggleLock()
    {
        if (_guardian.Status is GuardianStatus.Locked or GuardianStatus.WaitingDisplay or GuardianStatus.GaveUp)
        {
            _guardian.Unlock();
            _store.SaveState(_store.LoadState() with { Locked = false });
            _log?.Write("destravou", "");
            Publish();
            return;
        }

        var icons = _icons.Read();
        if (icons.Count == 0) return;
        _icons.DisableAutoArrange();
        var layout = _guardian.Lock(_now(), _display.Current(), icons);
        _store.Save(layout);
        _store.SaveState(_store.LoadState() with { Locked = true });
        _log?.Write("travou", $"{icons.Count} ícones");
        Flash?.Invoke("Gravado");
        Publish();
    }

    public void RestoreNow()
    {
        _guardian.ForceRestore();
        Tick();
    }

    public IReadOnlyList<SavedLayout> History() => _store.History();

    public void UseHistory(int index)
    {
        var layout = _store.PromoteFromHistory(index);
        _guardian.ReplaceLayout(layout);
        _store.SaveState(_store.LoadState() with { Locked = true });
        _log?.Write("historico", $"voltou ao layout de {layout.SavedAt:O}");
        Tick();
    }

    private void Publish(bool force = false)
    {
        if (!force && _lastStatus == _guardian.Status && _lastSavedAt == SavedAt) return;
        _lastStatus = _guardian.Status;
        _lastSavedAt = SavedAt;
        StatusChanged?.Invoke(_guardian.Status, SavedAt);
    }
}
