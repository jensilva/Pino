using System.Windows;
using Pino.App.Diagnostics;
using Pino.App.Platform;
using Pino.App.Shell;
using Pino.Core;

namespace Pino.App;

public partial class App : Application
{
    private SystemEvents? _events;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Directory.CreateDirectory(AppPaths.Folder);

        if (e.Args.Contains("--diagnostico"))
        {
            StartupRegistration.Ensure(AppPaths.ExePath, "--diagnostico");
            _events = new SystemEvents();
            new DiagnosticRunner(new ShellDesktopIcons(), new Win32DisplayReader(),
                new DiagnosticLog(AppPaths.DiagnosticLog), _events).Start();
            return;
        }

        if (e.Args.Contains("--preview-ui"))
        {
            Ui.UiPreview.Run(Shutdown);
            return;
        }

        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _events?.Dispose();
        base.OnExit(e);
    }
}
