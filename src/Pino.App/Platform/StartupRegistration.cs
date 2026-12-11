using Microsoft.Win32;

namespace Pino.App.Platform;

/// <summary>Entrada em HKCU\...\Run para iniciar com o Windows (sem administrador).</summary>
internal static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "Pino";

    public static void Ensure(string exePath, string? args = null)
    {
        var value = $"\"{exePath}\"" + (string.IsNullOrWhiteSpace(args) ? "" : " " + args);
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (key.GetValue(Name) as string != value) key.SetValue(Name, value);
    }

    public static void Remove()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        key?.DeleteValue(Name, throwOnMissingValue: false);
    }
}
