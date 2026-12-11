using Pino.Core;
using static Pino.Core.Tests.TestData;

namespace Pino.Core.Tests;

public class RestorePlannerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Plan_AllInPlace_ReturnsEmpty()
    {
        var saved = Layout(T0, Icon("a", 10, 10), Icon("b", 20, 20));
        Assert.Empty(RestorePlanner.Plan(saved, new[] { Icon("a", 10, 10), Icon("b", 20, 20) }));
    }

    [Fact]
    public void Plan_MovedIcon_ReturnsMoveToSavedPosition()
    {
        var saved = Layout(T0, Icon("a", 100, 200));
        var moves = RestorePlanner.Plan(saved, new[] { Icon("a", 500, 600) });
        Assert.Equal(new[] { new IconMove("a", 100, 200) }, moves);
    }

    [Fact]
    public void Plan_NewIcon_IsIgnored()
    {
        var saved = Layout(T0, Icon("a", 10, 10));
        Assert.Empty(RestorePlanner.Plan(saved, new[] { Icon("a", 10, 10), Icon("novo", 900, 900) }));
    }

    [Fact]
    public void Plan_DeletedIcon_IsIgnored()
    {
        var saved = Layout(T0, Icon("a", 10, 10), Icon("apagado", 50, 50));
        Assert.Empty(RestorePlanner.Plan(saved, new[] { Icon("a", 10, 10) }));
    }

    [Fact]
    public void Plan_RenamedIcon_OldIgnored_NewFree()
    {
        var saved = Layout(T0, Icon("a.txt", 10, 10));
        Assert.Empty(RestorePlanner.Plan(saved, new[] { Icon("b.txt", 400, 400) }));
    }

    [Fact]
    public void Plan_IconOnSecondMonitor_MovesBackToPrimaryPosition()
    {
        var saved = Layout(T0, Icon("a", 100, 100));
        var moves = RestorePlanner.Plan(saved, new[] { Icon("a", 3000, 100) });
        Assert.Equal(new[] { new IconMove("a", 100, 100) }, moves);
    }
}
