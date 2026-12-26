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
    private IReadOnlyList<IconPosition>? _lastIcons;
    private int _emptyReads;
    private string? _lastDisplayText;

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
        var display = _display.Current();
        if (_log is not null)
        {
            // Cada configuração de tela nova vai pro log: é o que explica um boot problemático.
            var text = DiagnosticLog.Describe(display);
            if (text != _lastDisplayText) _log.Write("tela", text);
            _lastDisplayText = text;
        }

        var icons = _icons.Read();
        if (icons.Count == 0)
        {
            // área de trabalho indisponível (Explorer reiniciando) — registra só a primeira vez seguida
            if (_emptyReads++ == 0) _log?.Write("icones", "nenhum ícone lido");
            return;
        }
        _emptyReads = 0;
        if (_log is not null)
        {
            if (_lastIcons is null) _log.Write("icones", $"{icons.Count} ícones lidos");
            else foreach (var line in DiagnosticLog.DescribeChanges(_lastIcons, icons)) _log.Write("mudou", line);
        }
        _lastIcons = icons;

        var decision = _guardian.Evaluate(_now(), display, icons);
        if (decision is Guardian.Restore restore)
        {
            // "Alinhar à grade" faz o Windows puxar os ícones de volta para a grade dele, que pode ter
            // mudado de espaçamento desde que o layout foi salvo (vira briga). Solta a grade antes.
            _icons.DisableAutoArrange();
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
            try { _store.SaveState(_store.LoadState() with { Locked = false }); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _log?.Write("erro", ex.Message); }
            _log?.Write("destravou", "");
            Publish();
            return;
        }

        var icons = _icons.Read();
        if (icons.Count == 0)
        {
            _log?.Write("erro", "travar: nenhum ícone lido");
            Flash?.Invoke("Não consegui ler os ícones");
            return;
        }
        _icons.DisableAutoArrange();
        var now = _now();
        var display = _display.Current();
        try
        {
            _store.Save(new SavedLayout(now, display, icons.ToList()));
            _store.SaveState(_store.LoadState() with { Locked = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log?.Write("erro", "gravar layout: " + ex.Message);
            Flash?.Invoke("Não consegui gravar");
            return;
        }
        _guardian.Lock(now, display, icons);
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
        SavedLayout layout;
        try
        {
            layout = _store.PromoteFromHistory(index);
            _store.SaveState(_store.LoadState() with { Locked = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentOutOfRangeException)
        {
            _log?.Write("erro", "layout anterior: " + ex.Message);
            Flash?.Invoke("Não consegui gravar");
            return;
        }
        _guardian.ReplaceLayout(layout);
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
