using Pino.Core;
using static Pino.Core.Tests.TestData;

namespace Pino.Core.Tests;

public class GuardianTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
    private static readonly IconPosition[] Saved = { Icon("a", 10, 10), Icon("b", 20, 20) };
    private static readonly IconPosition[] Moved = { Icon("a", 900, 900), Icon("b", 20, 20) };

    private static Guardian LockedGuardian()
    {
        var g = Guardian.Default();
        g.Load(null, locked: false);
        g.Lock(T0.AddMinutes(-10), Normal, Saved);
        return g;
    }

    private static Guardian.Decision At(Guardian g, double seconds, DisplayConfig display, IconPosition[] icons) =>
        g.Evaluate(T0.AddSeconds(seconds), display, icons);

    [Fact]
    public void NoLayout_IsFirstRun_NeverRestores()
    {
        var g = Guardian.Default();
        g.Load(null, locked: true);
        Assert.Equal(GuardianStatus.FirstRun, g.Status);
        Assert.IsType<Guardian.NoOp>(At(g, 0, Normal, Moved));
        Assert.IsType<Guardian.NoOp>(At(g, 30, Normal, Moved));
    }

    [Fact]
    public void Unlocked_NeverRestores()
    {
        var g = LockedGuardian();
        g.Unlock();
        Assert.Equal(GuardianStatus.Unlocked, g.Status);
        Assert.IsType<Guardian.NoOp>(At(g, 0, Normal, Moved));
        Assert.IsType<Guardian.NoOp>(At(g, 30, Normal, Moved));
    }

    [Fact]
    public void Locked_MovedIcon_RestoresAfterSettle()
    {
        var g = LockedGuardian();
        Assert.IsType<Guardian.NoOp>(At(g, 0, Normal, Moved));
        Assert.IsType<Guardian.NoOp>(At(g, 1, Normal, Moved));
        var d = Assert.IsType<Guardian.Restore>(At(g, 1.6, Normal, Moved));
        Assert.Equal(new[] { new IconMove("a", 10, 10) }, d.Moves);
    }

    [Fact]
    public void Locked_DisplayMismatch_WaitsThenRestoresWhenBack()
    {
        var g = LockedGuardian();
        Assert.IsType<Guardian.NoOp>(At(g, 0, Provisional, Moved));
        Assert.Equal(GuardianStatus.WaitingDisplay, g.Status);
        Assert.IsType<Guardian.NoOp>(At(g, 10, Provisional, Moved));

        Assert.IsType<Guardian.NoOp>(At(g, 20, Normal, Moved));
        Assert.Equal(GuardianStatus.Locked, g.Status);
        Assert.IsType<Guardian.NoOp>(At(g, 22.9, Normal, Moved));
        Assert.IsType<Guardian.Restore>(At(g, 23.1, Normal, Moved));
    }

    [Fact]
    public void Locked_GameResolution_DoesNotRequireRelock()
    {
        var g = LockedGuardian();
        At(g, 0, Normal, Saved);
        Assert.IsType<Guardian.NoOp>(At(g, 5, Provisional, Moved));
        Assert.IsType<Guardian.NoOp>(At(g, 600, Provisional, Moved));
        Assert.IsType<Guardian.NoOp>(At(g, 601, Normal, Moved));
        Assert.IsType<Guardian.Restore>(At(g, 605, Normal, Moved));
    }

    [Fact]
    public void RepeatedUndo_GivesUpAfter3AttemptsIn60s()
    {
        var g = LockedGuardian();
        double t = 0;
        // Cada ciclo: Windows bagunça, Pino restaura (ícones voltam), Windows desfaz de novo.
        for (var i = 0; i < 3; i++)
        {
            At(g, t, Normal, Moved);
            Assert.IsType<Guardian.Restore>(At(g, t + 2, Normal, Moved));
            At(g, t + 3, Normal, Saved);
            t += 5;
        }
        At(g, t, Normal, Moved);
        Assert.IsType<Guardian.NoOp>(At(g, t + 2, Normal, Moved));
        Assert.Equal(GuardianStatus.GaveUp, g.Status);
        Assert.IsType<Guardian.NoOp>(At(g, t + 20, Normal, Moved));
    }

    [Fact]
    public void GaveUp_ForceRestore_RestoresAgain()
    {
        var g = LockedGuardian();
        double t = 0;
        for (var i = 0; i < 4; i++) { At(g, t, Normal, Moved); At(g, t + 2, Normal, Moved); At(g, t + 3, Normal, Saved); t += 5; }
        Assert.Equal(GuardianStatus.GaveUp, g.Status);

        g.ForceRestore();

        Assert.Equal(GuardianStatus.Locked, g.Status);
        Assert.IsType<Guardian.Restore>(At(g, t, Normal, Moved));
    }

    [Fact]
    public void Lock_ReturnsLayoutWithAllCurrentIcons_IncludingNew()
    {
        var g = Guardian.Default();
        g.Load(null, locked: false);
        var icons = new[] { Icon("a", 10, 10), Icon("novo", 50, 50) };

        var layout = g.Lock(T0, Normal, icons);

        Assert.Equal(GuardianStatus.Locked, g.Status);
        Assert.Equal(icons, layout.Icons);
        Assert.Equal(T0, layout.SavedAt);
    }

    [Fact]
    public void ReplaceLayout_LocksAndRestoresChosenLayout()
    {
        var g = LockedGuardian();
        g.Unlock();
        At(g, 0, Normal, Saved);

        g.ReplaceLayout(new SavedLayout(T0, Normal, new[] { Icon("a", 300, 300) }));

        Assert.Equal(GuardianStatus.Locked, g.Status);
        var d = Assert.IsType<Guardian.Restore>(At(g, 1, Normal, Saved));
        Assert.Equal(new[] { new IconMove("a", 300, 300) }, d.Moves);
    }

    [Fact]
    public void GaveUp_RearmsOnceAfterWindow_ThenStaysGivenUp()
    {
        var g = LockedGuardian();
        double t = 0;
        for (var i = 0; i < 4; i++) { At(g, t, Normal, Moved); At(g, t + 2, Normal, Moved); At(g, t + 3, Normal, Saved); t += 5; }
        Assert.Equal(GuardianStatus.GaveUp, g.Status);

        // passou a janela de 60 s: tenta mais uma rodada
        At(g, 100, Normal, Moved);
        Assert.IsType<Guardian.Restore>(At(g, 102, Normal, Moved));
        Assert.Equal(GuardianStatus.Locked, g.Status);

        t = 103;
        At(g, t, Normal, Saved);
        for (var i = 0; i < 3; i++) { At(g, t + 1, Normal, Moved); At(g, t + 3, Normal, Moved); At(g, t + 4, Normal, Saved); t += 5; }
        Assert.Equal(GuardianStatus.GaveUp, g.Status);
        Assert.IsType<Guardian.NoOp>(At(g, 400, Normal, Moved));
        Assert.IsType<Guardian.NoOp>(At(g, 405, Normal, Moved));
    }
}
