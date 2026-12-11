using Pino.App.Platform;
using Velopack;

namespace Pino.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Ganchos do instalador (instalar/atualizar/desinstalar) precisam rodar antes de tudo.
        VelopackApp.Build()
            .OnBeforeUninstallFastCallback(_ => StartupRegistration.Remove())
            .Run();

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
