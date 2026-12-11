using Pino.Core;

namespace Pino.Core.Tests;

public sealed class DiagnosticLogTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pino-log-" + Guid.NewGuid().ToString("N"));
    private string LogPath => Path.Combine(_dir, "diagnostico.log");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    [Fact]
    public void Write_AppendsFormattedLine()
    {
        var log = new DiagnosticLog(LogPath, () => new DateTimeOffset(2026, 12, 11, 8, 5, 3, 42, TimeSpan.Zero));
        log.Write("display", "2560x1440");
        Assert.Equal("2026-12-11 08:05:03.042 | display | 2560x1440" + Environment.NewLine, File.ReadAllText(LogPath));
    }

    [Fact]
    public void Write_OverMaxSize_StartsFreshKeepingOld()
    {
        var log = new DiagnosticLog(LogPath, () => DateTimeOffset.UnixEpoch, maxBytes: 100);
        for (var i = 0; i < 10; i++) log.Write("x", new string('a', 20));
        Assert.True(new FileInfo(LogPath).Length <= 100);
        Assert.True(File.Exists(LogPath + ".old"));
    }

    [Fact]
    public void Describe_ListsMovedIcons()
    {
        var before = new[] { new IconPosition("a", "a", 1, 2), new IconPosition("b", "b", 5, 5) };
        var after = new[] { new IconPosition("a", "a", 10, 20), new IconPosition("b", "b", 5, 5), new IconPosition("c", "c", 0, 0) };
        Assert.Equal(new[] { "a: (1,2) -> (10,20)", "c: novo em (0,0)" }, DiagnosticLog.DescribeChanges(before, after));
    }
}
