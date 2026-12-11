namespace Pino.Core;

public sealed record IconMove(string Id, int X, int Y);

public static class RestorePlanner
{
    /// <summary>
    /// Movimentos para devolver ao lugar os ícones que estão no layout salvo e na tela.
    /// Ícones novos (só na tela) e apagados (só no salvo) são ignorados.
    /// </summary>
    public static IReadOnlyList<IconMove> Plan(SavedLayout saved, IReadOnlyList<IconPosition> current)
    {
        var target = new Dictionary<string, IconPosition>(StringComparer.OrdinalIgnoreCase);
        foreach (var icon in saved.Icons) target[icon.Id] = icon;

        var moves = new List<IconMove>();
        foreach (var icon in current)
        {
            if (target.TryGetValue(icon.Id, out var want) && (want.X != icon.X || want.Y != icon.Y))
                moves.Add(new IconMove(icon.Id, want.X, want.Y));
        }
        return moves;
    }
}
