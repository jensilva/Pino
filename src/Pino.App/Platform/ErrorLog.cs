namespace Pino.App.Platform;

/// <summary>Registra exceções não tratadas em %APPDATA%\Pino\erros.log.</summary>
internal static class ErrorLog
{
    public static void Write(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.Folder);
            File.AppendAllText(Path.Combine(AppPaths.Folder, "erros.log"),
                $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff} | {ex}{Environment.NewLine}");
        }
        catch
        {
            // nada a fazer
        }
    }
}
