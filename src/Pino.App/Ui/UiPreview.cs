using System.Windows.Threading;
using Pino.Core;

namespace Pino.App.Ui;

/// <summary>--preview-ui: mostra o botão passando pelos estados, sem mexer em ícones.</summary>
internal static class UiPreview
{
    public static void Run(Action exit)
    {
        var w = new GlassButtonWindow();
        var now = DateTimeOffset.Now;
        w.HistoryProvider = () => new[]
        {
            new SavedLayout(now.AddHours(-2), new DisplayConfig(Array.Empty<MonitorInfo>()), Array.Empty<IconPosition>()),
            new SavedLayout(now.AddDays(-1), new DisplayConfig(Array.Empty<MonitorInfo>()), Array.Empty<IconPosition>()),
        };
        w.ExitRequested += exit;
        var steps = new Action[]
        {
            () => w.Show(GuardianStatus.FirstRun, null),
            () => w.Show(GuardianStatus.Locked, now),
            () => w.Flash("Gravado"),
            () => w.Show(GuardianStatus.Unlocked, now),
            () => w.Show(GuardianStatus.WaitingDisplay, now),
            () => w.Show(GuardianStatus.Locked, now),
            () => w.Flash("Restaurado"),
            () => w.Show(GuardianStatus.GaveUp, now),
        };
        var i = 0;
        w.ToggleLockRequested += () => w.Flash("Gravado");
        w.RestoreNowRequested += () => w.Flash("Restaurado");
        steps[0]();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        timer.Tick += (_, _) => { i = (i + 1) % steps.Length; steps[i](); };
        timer.Start();
    }
}
