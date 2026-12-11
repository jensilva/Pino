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

    [Fact]
    public void DisplayConfig_Matches_RenumberedDeviceNames_True()
    {
        var renamed = new DisplayConfig(new[] { G7 with { DeviceName = "\\\\.\\DISPLAY3" }, Second with { DeviceName = "\\\\.\\DISPLAY4" } });
        Assert.True(Normal.Matches(renamed));
    }

    [Fact]
    public void DisplayConfig_Matches_PrimarySwapped_False()
    {
        var swapped = new DisplayConfig(new[] { G7 with { IsPrimary = false }, Second with { IsPrimary = true } });
        Assert.False(Normal.Matches(swapped));
    }
}
