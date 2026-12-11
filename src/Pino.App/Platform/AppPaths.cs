namespace Pino.App.Platform;

internal static class AppPaths
{
    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Pino");

    public static string DiagnosticLog => Path.Combine(Folder, "diagnostico.log");

    public static string ExePath => Environment.ProcessPath ?? throw new InvalidOperationException("Sem caminho do exe.");
}
