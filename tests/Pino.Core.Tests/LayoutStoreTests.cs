using Pino.Core;
using static Pino.Core.Tests.TestData;

namespace Pino.Core.Tests;

public sealed class LayoutStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pino-tests-" + Guid.NewGuid().ToString("N"));
    private static readonly DateTimeOffset T0 = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    [Fact]
    public void Save_ThenLoadCurrent_RoundTrips()
    {
        var layout = Layout(T0, Icon("C:\\Users\\a\\Desktop\\a.txt", 10, 20), Icon("::{645FF040}", 30, 40));
        new LayoutStore(_dir).Save(layout);

        var loaded = new LayoutStore(_dir).LoadCurrent();

        Assert.NotNull(loaded);
        Assert.Equal(T0, loaded!.SavedAt);
        Assert.Equal(layout.Icons, loaded.Icons);
        Assert.True(loaded.Display.Matches(Normal));
    }

    [Fact]
    public void Save_KeepsAtMost10InHistory()
    {
        var store = new LayoutStore(_dir);
        for (var i = 0; i < 12; i++)
            store.Save(Layout(T0.AddMinutes(i), Icon("a", i, i)));

        var history = store.History();

        Assert.Equal(10, history.Count);
        Assert.Equal(T0.AddMinutes(10), history[0].SavedAt);
        Assert.Equal(T0.AddMinutes(11), store.LoadCurrent()!.SavedAt);
    }

    [Fact]
    public void PromoteFromHistory_MakesItCurrent_AndPushesOldCurrentToHistory()
    {
        var store = new LayoutStore(_dir);
        store.Save(Layout(T0, Icon("a", 1, 1)));
        store.Save(Layout(T0.AddMinutes(1), Icon("a", 2, 2)));

        var promoted = store.PromoteFromHistory(0);

        Assert.Equal(T0, promoted.SavedAt);
        Assert.Equal(T0, store.LoadCurrent()!.SavedAt);
        Assert.Equal(T0.AddMinutes(1), store.History()[0].SavedAt);
    }

    [Fact]
    public void LoadCurrent_CorruptFile_RenamesToBak_ReturnsNull()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "layout.json"), "{lixo");

        var loaded = new LayoutStore(_dir).LoadCurrent();

        Assert.Null(loaded);
        Assert.True(File.Exists(Path.Combine(_dir, "layout.json.bak")));
        Assert.False(File.Exists(Path.Combine(_dir, "layout.json")));
    }

    [Fact]
    public void LoadCurrent_MissingFile_ReturnsNull()
    {
        Assert.Null(new LayoutStore(_dir).LoadCurrent());
    }

    [Fact]
    public void LoadState_MissingFile_ReturnsUnlockedNoLog()
    {
        Assert.Equal(new AppState(false, false), new LayoutStore(_dir).LoadState());
    }

    [Fact]
    public void SaveState_ThenLoadState_RoundTrips()
    {
        new LayoutStore(_dir).SaveState(new AppState(true, true));
        Assert.Equal(new AppState(true, true), new LayoutStore(_dir).LoadState());
    }

    [Fact]
    public void LoadCurrent_JsonWithNullFields_TreatedAsCorrupt()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "layout.json"), "{}");

        Assert.Null(new LayoutStore(_dir).LoadCurrent());
        Assert.True(File.Exists(Path.Combine(_dir, "layout.json.bak")));
    }

    [Fact]
    public void History_CorruptEntry_IsSkipped_AndIndexesStayConsistent()
    {
        var store = new LayoutStore(_dir);
        store.Save(Layout(T0, Icon("a", 1, 1)));
        store.Save(Layout(T0.AddMinutes(1), Icon("a", 2, 2)));
        store.Save(Layout(T0.AddMinutes(2), Icon("a", 3, 3)));
        // history: [T0+1, T0]; corrompe o mais recente (T0+1)
        var newest = Directory.GetFiles(Path.Combine(_dir, "history")).OrderByDescending(f => f).First();
        File.WriteAllText(newest, "{lixo");

        var history = store.History();
        Assert.Single(history);
        Assert.Equal(T0, history[0].SavedAt);

        var promoted = store.PromoteFromHistory(0);
        Assert.Equal(T0, promoted.SavedAt);
    }
}
