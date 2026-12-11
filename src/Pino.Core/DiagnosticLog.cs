using System.Globalization;

namespace Pino.Core;

/// <summary>Log leve em texto, uma linha por evento. Passou de <c>maxBytes</c>, vira <c>.old</c> e recomeça.</summary>
public sealed class DiagnosticLog
{
    private readonly string _path;
    private readonly Func<DateTimeOffset> _now;
    private readonly long _maxBytes;
    private readonly object _gate = new();

    public DiagnosticLog(string path, Func<DateTimeOffset>? now = null, long maxBytes = 5 * 1024 * 1024)
    {
        _path = path;
        _now = now ?? (() => DateTimeOffset.Now);
        _maxBytes = maxBytes;
    }

    public void Write(string kind, string detail)
    {
        var line = $"{_now().ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)} | {kind} | {detail}{Environment.NewLine}";
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                if (File.Exists(_path) && new FileInfo(_path).Length + line.Length > _maxBytes)
                    File.Move(_path, _path + ".old", overwrite: true);
                File.AppendAllText(_path, line);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Log nunca derruba o app.
            }
        }
    }

    public static IReadOnlyList<string> DescribeChanges(IReadOnlyList<IconPosition> before, IReadOnlyList<IconPosition> after)
    {
        var old = before.ToDictionary(i => i.Id, StringComparer.OrdinalIgnoreCase);
        var lines = new List<string>();
        foreach (var icon in after)
        {
            if (!old.TryGetValue(icon.Id, out var prev))
                lines.Add($"{icon.DisplayName}: novo em ({icon.X},{icon.Y})");
            else if (prev.X != icon.X || prev.Y != icon.Y)
                lines.Add($"{icon.DisplayName}: ({prev.X},{prev.Y}) -> ({icon.X},{icon.Y})");
        }
        var now = after.Select(i => i.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        lines.AddRange(before.Where(i => !now.Contains(i.Id)).Select(i => $"{i.DisplayName}: sumiu"));
        return lines;
    }

    public static string Describe(DisplayConfig display) =>
        string.Join("; ", display.Monitors.Select(m =>
            $"{m.DeviceName}{(m.IsPrimary ? "*" : "")} {m.Width}x{m.Height}@({m.Left},{m.Top}) {m.Dpi}dpi"));
}
