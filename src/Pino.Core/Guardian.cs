namespace Pino.Core;

public enum GuardianStatus { FirstRun, Unlocked, Locked, WaitingDisplay, GaveUp }

/// <summary>
/// Decide quando devolver os ícones ao lugar. Não toca em nada sozinho: quem chama
/// executa a <see cref="Restore"/> devolvida por <see cref="Evaluate"/>.
/// </summary>
public sealed class Guardian
{
    public abstract record Decision;
    public sealed record NoOp : Decision;
    public sealed record Restore(IReadOnlyList<IconMove> Moves) : Decision;

    private static readonly NoOp Nothing = new();

    private readonly TimeSpan _settle;
    private readonly TimeSpan _displayStable;
    private readonly int _maxAttempts;
    private readonly TimeSpan _attemptWindow;

    private SavedLayout? _layout;
    private IReadOnlyList<IconPosition>? _lastIcons;
    private DateTimeOffset? _iconsChangedAt;
    private DisplayConfig? _lastDisplay;
    private DateTimeOffset? _displayChangedAt;
    private readonly List<DateTimeOffset> _attempts = new();
    private bool _forced;
    private bool _rearmed;

    public Guardian(TimeSpan settle, TimeSpan displayStable, int maxAttempts, TimeSpan attemptWindow)
    {
        _settle = settle;
        _displayStable = displayStable;
        _maxAttempts = maxAttempts;
        _attemptWindow = attemptWindow;
    }

    public static Guardian Default() =>
        new(TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(3), 3, TimeSpan.FromSeconds(60));

    public GuardianStatus Status { get; private set; } = GuardianStatus.FirstRun;

    public SavedLayout? Layout => _layout;

    public void Load(SavedLayout? layout, bool locked)
    {
        _layout = layout;
        Status = layout is null ? GuardianStatus.FirstRun
               : locked ? GuardianStatus.Locked
               : GuardianStatus.Unlocked;
    }

    public SavedLayout Lock(DateTimeOffset now, DisplayConfig display, IReadOnlyList<IconPosition> icons)
    {
        _layout = new SavedLayout(now, display, icons.ToList());
        Status = GuardianStatus.Locked;
        _attempts.Clear();
        _lastIcons = icons;
        _iconsChangedAt = null;
        _lastDisplay = display;
        _displayChangedAt = null;
        _forced = false;
        _rearmed = false;
        return _layout;
    }

    public void Unlock()
    {
        if (_layout is not null) Status = GuardianStatus.Unlocked;
    }

    /// <summary>Usa um layout do histórico: trava e restaura na próxima avaliação.</summary>
    public void ReplaceLayout(SavedLayout layout)
    {
        _layout = layout;
        Status = GuardianStatus.Locked;
        _attempts.Clear();
        _forced = true;
        _rearmed = false;
    }

    /// <summary>"Restaurar agora": zera as tentativas e restaura sem esperar.</summary>
    public void ForceRestore()
    {
        _attempts.Clear();
        _forced = true;
        _rearmed = false;
        if (Status == GuardianStatus.GaveUp) Status = GuardianStatus.Locked;
    }

    public Decision Evaluate(DateTimeOffset now, DisplayConfig display, IReadOnlyList<IconPosition> icons)
    {
        if (_lastIcons is null || !SameIcons(_lastIcons, icons))
        {
            _iconsChangedAt = now;
            _lastIcons = icons;
        }

        if (_lastDisplay is null)
        {
            _lastDisplay = display;
        }
        else if (!_lastDisplay.Matches(display))
        {
            _lastDisplay = display;
            _displayChangedAt = now;
            if (Status == GuardianStatus.GaveUp)
            {
                Status = GuardianStatus.Locked;
                _attempts.Clear();
            }
            _rearmed = false;
        }

        if (_layout is null || Status is GuardianStatus.FirstRun or GuardianStatus.Unlocked)
            return Nothing;

        if (!display.Matches(_layout.Display))
        {
            if (Status != GuardianStatus.GaveUp) Status = GuardianStatus.WaitingDisplay;
            return Nothing;
        }
        if (Status == GuardianStatus.WaitingDisplay) Status = GuardianStatus.Locked;
        if (Status == GuardianStatus.GaveUp)
        {
            // Uma nova rodada de tentativas depois que a janela passa (ex.: boot demorado do G7).
            if (_rearmed || _attempts.Count == 0 || now - _attempts.Max() <= _attemptWindow) return Nothing;
            _rearmed = true;
            _attempts.Clear();
            Status = GuardianStatus.Locked;
        }

        var forced = _forced;
        _forced = false;
        if (!forced)
        {
            if (_displayChangedAt is { } d && now - d < _displayStable) return Nothing;
            if (_iconsChangedAt is { } c && now - c < _settle) return Nothing;
        }

        var moves = RestorePlanner.Plan(_layout, icons);
        if (moves.Count == 0) return Nothing;

        _attempts.RemoveAll(a => now - a > _attemptWindow);
        if (_attempts.Count >= _maxAttempts)
        {
            Status = GuardianStatus.GaveUp;
            return Nothing;
        }
        _attempts.Add(now);
        return new Restore(moves);
    }

    private static bool SameIcons(IReadOnlyList<IconPosition> a, IReadOnlyList<IconPosition> b)
    {
        if (a.Count != b.Count) return false;
        var set = new HashSet<IconPosition>(a);
        return b.All(set.Contains);
    }
}
