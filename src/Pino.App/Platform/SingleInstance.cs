namespace Pino.App.Platform;

internal static class SingleInstance
{
    private static Mutex? _mutex;
    private static EventWaitHandle? _summon;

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

    /// <summary>Segunda instância: pede para a primeira mostrar o botão.</summary>
    public static void SummonFirst(string name)
    {
        try
        {
            using var signal = EventWaitHandle.OpenExisting(name + ".Mostrar");
            signal.Set();
        }
        catch (Exception ex) when (ex is WaitHandleCannotBeOpenedException or UnauthorizedAccessException or IOException)
        {
            // Primeira instância antiga (sem o sinal) ou fechando: nada a fazer.
        }
    }

    /// <summary>Primeira instância: chama <paramref name="onSummon"/> (fora da thread da UI) a cada pedido.</summary>
    public static void ListenForSummon(string name, Action onSummon)
    {
        _summon = new EventWaitHandle(false, EventResetMode.AutoReset, name + ".Mostrar");
        ThreadPool.RegisterWaitForSingleObject(_summon, (_, _) => onSummon(), null, Timeout.Infinite, executeOnlyOnce: false);
    }
}
