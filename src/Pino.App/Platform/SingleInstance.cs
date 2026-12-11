namespace Pino.App.Platform;

internal static class SingleInstance
{
    private static Mutex? _mutex;

    /// <summary>true se esta é a única instância; o mutex vive até o processo sair.</summary>
    public static bool TryAcquire(string name)
    {
        _mutex = new Mutex(initiallyOwned: true, name, out var created);
        if (!created)
        {
            _mutex.Dispose();
            _mutex = null;
        }
        return created;
    }
}
