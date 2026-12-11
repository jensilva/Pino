using Pino.Core;

namespace Pino.Core.Tests;

internal static class TestData
{
    public static MonitorInfo G7 => new("\\\\.\\DISPLAY1", 0, 0, 2560, 1440, 96, true);
    public static MonitorInfo Second => new("\\\\.\\DISPLAY2", 2560, 0, 1920, 1080, 96, false);
    public static DisplayConfig Normal => new(new[] { G7, Second });
    public static DisplayConfig Provisional => new(new[] { G7 with { Width = 1920, Height = 1080 }, Second });

    public static IconPosition Icon(string id, int x, int y) => new(id, id, x, y);

    public static SavedLayout Layout(DateTimeOffset at, params IconPosition[] icons) => new(at, Normal, icons);
}
