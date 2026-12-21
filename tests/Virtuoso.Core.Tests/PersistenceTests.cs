namespace Virtuoso.Core.Tests;

using Xunit;
using Virtuoso.Core.Configuration;
using Virtuoso.Core.Persistence;

public class PersistenceTests : IDisposable
{
    private readonly string _tempDir;

    public PersistenceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"virtuoso-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose() => Directory.Delete(_tempDir, true);

    [Fact]
    public void SettingsStore_SaveAndReload()
    {
        var path = Path.Combine(_tempDir, "settings.json");
        var store = new JsonSettingsStore(path);
        store.Save(new PlayerOptions { Speed = 1.5, TapDurationMs = 100 });

        var store2 = new JsonSettingsStore(path);
        Assert.Equal(1.5, store2.Player.Speed);
        Assert.Equal(100, store2.Player.TapDurationMs);
    }

    [Fact]
    public void ProfileStore_AddAndRemove()
    {
        var path = Path.Combine(_tempDir, "profiles.json");
        var store = new JsonProfileStore(path);

        store.Add(new InstrumentOptions { Name = "Piano", Keys = new() { ["C4"] = "A" } });
        Assert.Single(store.Instruments);
        Assert.NotNull(store.GetByName("Piano"));

        store.Remove("Piano");
        Assert.Empty(store.Instruments);
    }

    [Fact]
    public void LibraryStore_AddUpdateRemove()
    {
        var path = Path.Combine(_tempDir, "library.json");
        var store = new JsonLibraryStore(path);

        store.Add(new LibraryEntry { FilePath = "/test.mid", DisplayName = "Test" });
        Assert.Single(store.Entries);

        store.Update(new LibraryEntry { FilePath = "/test.mid", DisplayName = "Updated" });
        Assert.Equal("Updated", store.GetByPath("/test.mid")?.DisplayName);

        store.Remove("/test.mid");
        Assert.Empty(store.Entries);
    }

    [Fact]
    public void Stores_HandleMissingFile()
    {
        var settings = new JsonSettingsStore(Path.Combine(_tempDir, "nope.json"));
        Assert.NotNull(settings.Player);

        var profiles = new JsonProfileStore(Path.Combine(_tempDir, "nope2.json"));
        Assert.Empty(profiles.Instruments);

        var library = new JsonLibraryStore(Path.Combine(_tempDir, "nope3.json"));
        Assert.Empty(library.Entries);
    }
}
