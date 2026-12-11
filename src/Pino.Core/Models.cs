namespace Pino.Core;

/// <summary>Posição de um ícone da área de trabalho. <see cref="Id"/> é o parsing name do item.</summary>
public sealed record IconPosition(string Id, string DisplayName, int X, int Y);

public sealed record MonitorInfo(string DeviceName, int Left, int Top, int Width, int Height, int Dpi, bool IsPrimary);

public sealed record DisplayConfig(IReadOnlyList<MonitorInfo> Monitors)
{
    /// <summary>Mesmos monitores (por nome), com mesma posição, resolução e DPI. Ordem não importa.</summary>
    public bool Matches(DisplayConfig other)
    {
        if (Monitors.Count != other.Monitors.Count) return false;
        foreach (var m in Monitors)
        {
            var o = other.Monitors.FirstOrDefault(x => x.DeviceName == m.DeviceName);
            if (o is null) return false;
            if (o.Left != m.Left || o.Top != m.Top || o.Width != m.Width || o.Height != m.Height || o.Dpi != m.Dpi)
                return false;
        }
        return true;
    }
}

public sealed record SavedLayout(DateTimeOffset SavedAt, DisplayConfig Display, IReadOnlyList<IconPosition> Icons);

public sealed record AppState(bool Locked, bool DiagnosticLog);
