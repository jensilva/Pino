using System.Windows;
using Pino.App.Diagnostics;
using Pino.App.Platform;
using Pino.App.Shell;
using Pino.App.Ui;
using Pino.Core;

namespace Pino.App;

public partial class App : Application
{
    private SystemEvents? _events;
    private PinoController? _controller;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) => { ErrorLog.Write(args.Exception); args.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => { if (args.ExceptionObject is Exception ex) ErrorLog.Write(ex); };
        Directory.CreateDirectory(AppPaths.Folder);

        if (e.Args.Contains("--preview-ui"))
        {
            UiPreview.Run(Shutdown);
            return;
        }

        if (!SingleInstance.TryAcquire(@"Local\Pino"))
        {
            SingleInstance.SummonFirst(@"Local\Pino");
            Shutdown();
            return;
        }

        if (e.Args.Contains("--diagnostico"))
        {
            StartupRegistration.Ensure(AppPaths.ExePath, "--diagnostico");
            _events = new SystemEvents();
            var diag = new DiagnosticLog(AppPaths.DiagnosticLog);
            new DiagnosticRunner(new ShellDesktopIcons(diag), new Win32DisplayReader(), diag, _events).Start();
            return;
        }

        try { StartupRegistration.Ensure(AppPaths.ExePath); } catch (Exception ex) { ErrorLog.Write(ex); }
        var store = new LayoutStore(AppPaths.Folder);
        // Log leve sempre ligado (máx. 5 MB): é o que permite investigar um boot problemático.
        var log = new DiagnosticLog(AppPaths.DiagnosticLog);
        var engine = new PinoEngine(new ShellDesktopIcons(log), new Win32DisplayReader(), store, Guardian.Default(), log: log);
        var ui = new GlassButtonWindow();
        _controller = new PinoController(engine, ui, new SystemEvents(), () => { ui.AllowClose = true; Shutdown(); }, log);
        _controller.Start();
        var controller = _controller;
        SingleInstance.ListenForSummon(@"Local\Pino", () => Dispatcher.BeginInvoke(controller.Summon));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        _events?.Dispose();
        base.OnExit(e);
    }
}
