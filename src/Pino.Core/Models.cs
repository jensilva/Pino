namespace Pino.Core;

/// <summary>Posição de um ícone da área de trabalho. <see cref="Id"/> é o parsing name do item.</summary>
public sealed record IconPosition(string Id, string DisplayName, int X, int Y);

public sealed record MonitorInfo(string DeviceName, int Left, int Top, int Width, int Height, int Dpi, bool IsPrimary);

public sealed record DisplayConfig(IReadOnlyList<MonitorInfo> Monitors)
{
    /// <summary>
    /// Mesmo conjunto de monitores, comparando posição, resolução, DPI e qual é o principal.
    /// O nome (\\.\DISPLAYn) é ignorado porque o Windows pode renumerar depois de um hot-plug.
    /// </summary>
    public bool Matches(DisplayConfig other)
    {
        if (Monitors.Count != other.Monitors.Count) return false;
        static (int, int, int, int, int, bool) Key(MonitorInfo m) => (m.Left, m.Top, m.Width, m.Height, m.Dpi, m.IsPrimary);
        var remaining = other.Monitors.Select(Key).ToList();
        foreach (var m in Monitors)
            if (!remaining.Remove(Key(m))) return false;
        return true;
    }
}

public sealed record SavedLayout(DateTimeOffset SavedAt, DisplayConfig Display, IReadOnlyList<IconPosition> Icons);

public sealed record AppState(bool Locked, bool DiagnosticLog);
