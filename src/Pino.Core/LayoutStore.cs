using System.Text.Json;

namespace Pino.Core;

/// <summary>
/// Guarda o layout atual em <c>layout.json</c>, as versões anteriores em <c>history/</c>
/// (no máximo <see cref="MaxHistory"/>) e o estado do app em <c>state.json</c>.
/// </summary>
public sealed class LayoutStore
{
    public const int MaxHistory = 10;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private readonly string _folder;

    public LayoutStore(string folder) => _folder = folder;

    private string CurrentPath => Path.Combine(_folder, "layout.json");
    private string StatePath => Path.Combine(_folder, "state.json");
    private string HistoryDir => Path.Combine(_folder, "history");

    public SavedLayout? LoadCurrent()
    {
        if (!File.Exists(CurrentPath)) return null;
        var layout = ReadLayout(CurrentPath);
        if (layout is null)
            File.Move(CurrentPath, CurrentPath + ".bak", overwrite: true);
        return layout;
    }

    /// <summary>Salva como atual; o atual anterior vai para o histórico.</summary>
    public void Save(SavedLayout layout)
    {
        var previous = File.Exists(CurrentPath) ? ReadLayout(CurrentPath) : null;
        if (previous is not null) PushHistory(previous);
        WriteAtomic(CurrentPath, layout);
    }

    /// <summary>Mais recente primeiro.</summary>
    public IReadOnlyList<SavedLayout> History() => ReadableHistory().Select(h => h.Layout).ToList();

    /// <summary>O índice é o mesmo de <see cref="History"/> (versões ilegíveis ficam de fora nos dois).</summary>
    public SavedLayout PromoteFromHistory(int index)
    {
        var entries = ReadableHistory();
        if (index < 0 || index >= entries.Count) throw new ArgumentOutOfRangeException(nameof(index));
        var (path, chosen) = entries[index];
        File.Delete(path);
        Save(chosen);
        return chosen;
    }

    private List<(string Path, SavedLayout Layout)> ReadableHistory() =>
        HistoryFiles()
            .Select(f => (Path: f, Layout: ReadLayout(f)))
            .Where(x => x.Layout is not null)
            .Select(x => (x.Path, x.Layout!))
            .ToList();

    /// <summary>JSON válido mas incompleto (ex.: "{}") conta como corrompido.</summary>
    private static SavedLayout? ReadLayout(string path)
    {
        var l = TryRead<SavedLayout>(path);
        if (l?.Display?.Monitors is null || l.Icons is null) return null;
        if (l.Icons.Any(i => i is null || i.Id is null) || l.Display.Monitors.Any(m => m is null)) return null;
        return l;
    }

    public AppState LoadState() =>
        (File.Exists(StatePath) ? TryRead<AppState>(StatePath) : null) ?? new AppState(false, false);

    public void SaveState(AppState state) => WriteAtomic(StatePath, state);

    private void PushHistory(SavedLayout layout)
    {
        Directory.CreateDirectory(HistoryDir);
        var files = HistoryFiles();
        long next = files.Count == 0 ? 1 : SequenceOf(files[0]) + 1;
        WriteAtomic(Path.Combine(HistoryDir, next.ToString("D12") + ".json"), layout);
        foreach (var old in HistoryFiles().Skip(MaxHistory)) File.Delete(old);
    }

    private List<string> HistoryFiles() =>
        Directory.Exists(HistoryDir)
            ? Directory.GetFiles(HistoryDir, "*.json").OrderByDescending(SequenceOf).ToList()
            : new List<string>();

    private static long SequenceOf(string path) =>
        long.TryParse(Path.GetFileNameWithoutExtension(path), out var n) ? n : 0;

    private static T? TryRead<T>(string path) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json); }
        catch (JsonException) { return null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private void WriteAtomic<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Json));
        File.Move(tmp, path, overwrite: true);
    }
}
