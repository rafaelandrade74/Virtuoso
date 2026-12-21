namespace Virtuoso.Core.Persistence;

using Virtuoso.Core.Configuration;

public class SettingsData
{
    public PlayerOptions Player { get; set; } = new();
    public HotkeyOptions Hotkeys { get; set; } = new();
}

public class JsonSettingsStore : JsonFileStore<SettingsData>, ISettingsStore
{
    public JsonSettingsStore() : base(DefaultAppDataPath("settings.json")) { }
    public JsonSettingsStore(string path) : base(path) { }

    public PlayerOptions Player => Data.Player;
    public HotkeyOptions Hotkeys => Data.Hotkeys;

    public void Save(PlayerOptions player) { Data.Player = player; Persist(); }
    public void Save(HotkeyOptions hotkeys) { Data.Hotkeys = hotkeys; Persist(); }
}
