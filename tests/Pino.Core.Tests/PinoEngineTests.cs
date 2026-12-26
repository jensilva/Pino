using Pino.Core;
using static Pino.Core.Tests.TestData;

namespace Pino.Core.Tests;

public sealed class PinoEngineTests : IDisposable
{
    private sealed class FakeIcons : IDesktopIcons
    {
        public List<IconPosition> Icons = new();
        public List<IconMove> Applied = new();
        public int AutoArrangeOff;
        public IReadOnlyList<IconPosition> Read() => Icons.ToList();
        public void Apply(IReadOnlyList<IconMove> moves)
        {
            Applied.AddRange(moves);
            foreach (var m in moves)
            {
                var i = Icons.FindIndex(x => x.Id == m.Id);
                Icons[i] = Icons[i] with { X = m.X, Y = m.Y };
            }
        }
        public void DisableAutoArrange() => AutoArrangeOff++;
    }

    private sealed class FakeDisplay : IDisplayReader
    {
        public DisplayConfig Config = Normal;
        public DisplayConfig Current() => Config;
    }

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pino-engine-" + Guid.NewGuid().ToString("N"));
    private readonly FakeIcons _icons = new() { Icons = { Icon("a", 10, 10), Icon("b", 20, 20) } };
    private readonly FakeDisplay _display = new();
    private DateTimeOffset _now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
    private readonly List<string> _flashes = new();

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    private PinoEngine NewEngine()
    {
        var e = new PinoEngine(_icons, _display, new LayoutStore(_dir), Guardian.Default(), () => _now);
        e.Flash += _flashes.Add;
        e.Start();
        return e;
    }

    private void Wait(double seconds) => _now = _now.AddSeconds(seconds);

    [Fact]
    public void Start_NoLayout_IsFirstRun()
    {
        Assert.Equal(GuardianStatus.FirstRun, NewEngine().Status);
    }

    [Fact]
    public void ToggleLock_FromFirstRun_SavesLocksAndFlashesGravado()
    {
        var e = NewEngine();
        e.ToggleLock();

        Assert.Equal(GuardianStatus.Locked, e.Status);
        Assert.Equal(1, _icons.AutoArrangeOff);
        Assert.Equal(new[] { "Gravado" }, _flashes);
        Assert.Equal(2, new LayoutStore(_dir).LoadCurrent()!.Icons.Count);
        Assert.True(new LayoutStore(_dir).LoadState().Locked);
    }

    [Fact]
    public void ToggleLock_WhenLocked_UnlocksAndPersists()
    {
        var e = NewEngine();
        e.ToggleLock();
        e.ToggleLock();

        Assert.Equal(GuardianStatus.Unlocked, e.Status);
        Assert.False(new LayoutStore(_dir).LoadState().Locked);
    }

    [Fact]
    public void ToggleLock_DesktopUnavailable_DoesNotLock_AndSaysSo()
    {
        _icons.Icons.Clear();
        var e = NewEngine();
        e.ToggleLock();
        Assert.Equal(GuardianStatus.FirstRun, e.Status);
        Assert.Null(new LayoutStore(_dir).LoadCurrent());
        Assert.Equal("Não consegui ler os ícones", _flashes[^1]);
    }

    [Fact]
    public void Tick_LogsIconChanges()
    {
        var logPath = Path.Combine(_dir, "diag.log");
        var e = new PinoEngine(_icons, _display, new LayoutStore(_dir), Guardian.Default(), () => _now, new DiagnosticLog(logPath));
        e.Start();
        e.Tick();
        _icons.Icons[0] = Icon("a", 500, 500);
        e.Tick();

        var text = File.ReadAllText(logPath);
        Assert.Contains("a: (10,10) -> (500,500)", text);
    }

    [Fact]
    public void Tick_LogsDisplayWhenItChanges_EvenWithoutIcons()
    {
        var logPath = Path.Combine(_dir, "diag.log");
        var e = new PinoEngine(_icons, _display, new LayoutStore(_dir), Guardian.Default(), () => _now, new DiagnosticLog(logPath));
        e.Start();
        e.Tick();
        e.Tick();
        _display.Config = Provisional;
        _icons.Icons.Clear(); // Explorer ainda se recompondo: a tela nova precisa ir pro log mesmo assim
        e.Tick();

        var lines = File.ReadAllLines(logPath).Where(l => l.Contains("| tela |")).ToList();
        Assert.Equal(2, lines.Count);
        Assert.Contains("1920x1080", lines[1]);
    }

    [Fact]
    public void Tick_Locked_MovedIcon_AppliesAndFlashesRestaurado()
    {
        var e = NewEngine();
        e.ToggleLock();
        _icons.Icons[0] = Icon("a", 700, 700);

        e.Tick();
        Wait(2);
        e.Tick();

        Assert.Equal(new[] { new IconMove("a", 10, 10) }, _icons.Applied);
        Assert.Equal(Icon("a", 10, 10), _icons.Icons[0]);
        Assert.Equal("Restaurado", _flashes[^1]);
    }

    [Fact]
    public void Tick_DesktopUnavailable_DoesNothing()
    {
        var e = NewEngine();
        e.ToggleLock();
        var saved = _icons.Icons.ToList();
        _icons.Icons.Clear();

        e.Tick();
        Wait(5);
        e.Tick();

        Assert.Empty(_icons.Applied);
        _icons.Icons.AddRange(saved);
    }

    [Fact]
    public void Start_AfterRestart_KeepsLockedAndRestores()
    {
        NewEngine().ToggleLock();
        _icons.Icons[1] = Icon("b", 2000, 900);

        var e = NewEngine();
        Assert.Equal(GuardianStatus.Locked, e.Status);
        e.Tick();
        Wait(2);
        e.Tick();

        Assert.Equal(Icon("b", 20, 20), _icons.Icons[1]);
    }

    [Fact]
    public void UseHistory_RestoresOlderLayoutRightAway()
    {
        var e = NewEngine();
        e.ToggleLock();                       // layout 1: a(10,10)
        e.ToggleLock();                       // destrava
        _icons.Icons[0] = Icon("a", 400, 400);
        Wait(60);
        e.ToggleLock();                       // layout 2: a(400,400)

        e.UseHistory(0);                      // volta ao layout 1

        Assert.Equal(GuardianStatus.Locked, e.Status);
        Assert.Equal(Icon("a", 10, 10), _icons.Icons[0]);
    }

    [Fact]
    public void RestoreNow_AppliesImmediately()
    {
        var e = NewEngine();
        e.ToggleLock();
        _icons.Icons[0] = Icon("a", 700, 700);

        e.RestoreNow();

        Assert.Equal(Icon("a", 10, 10), _icons.Icons[0]);
    }

    [Fact]
    public void ToggleLock_SaveFails_FlashesErrorAndDoesNotLock()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "layout.json")); // impede gravar o arquivo
        var e = NewEngine();

        e.ToggleLock();

        Assert.Equal(GuardianStatus.FirstRun, e.Status);
        Assert.Equal("Não consegui gravar", _flashes[^1]);
    }

    [Fact]
    public void Tick_Restore_FreesIconsFromGridBeforeMoving()
    {
        var e = NewEngine();
        e.ToggleLock();
        var before = _icons.AutoArrangeOff;
        _icons.Icons[0] = Icon("a", 700, 700);

        e.Tick();
        Wait(2);
        e.Tick();

        Assert.Equal(before + 1, _icons.AutoArrangeOff);
        Assert.Equal(Icon("a", 10, 10), _icons.Icons[0]);
    }
}
