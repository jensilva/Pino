using Pino.Core;
using static Pino.Core.Tests.TestData;

namespace Pino.Core.Tests;

public class DisplayConfigTests
{
    [Fact]
    public void DisplayConfig_Matches_IgnoresOrder()
    {
        var a = new DisplayConfig(new[] { G7, Second });
        var b = new DisplayConfig(new[] { Second, G7 });
        Assert.True(a.Matches(b));
    }

    [Fact]
    public void DisplayConfig_Matches_DifferentResolution_False()
    {
        Assert.False(Normal.Matches(Provisional));
    }

    [Fact]
    public void DisplayConfig_Matches_DifferentDpi_False()
    {
        var other = new DisplayConfig(new[] { G7 with { Dpi = 120 }, Second });
        Assert.False(Normal.Matches(other));
    }

    [Fact]
    public void DisplayConfig_Matches_MissingMonitor_False()
    {
        Assert.False(Normal.Matches(new DisplayConfig(new[] { G7 })));
    }
}
