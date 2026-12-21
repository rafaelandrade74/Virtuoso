namespace Virtuoso.Core.Persistence;

using Virtuoso.Core.Configuration;

public class SettingsData
{
    public PlayerOptions Player { get; set; } = new();
    public HotkeyOptions Hotkeys { get; set; } = new();
    public string? ActiveInstrumentName { get; set; }
}

public class JsonSettingsStore : JsonFileStore<SettingsData>, ISettingsStore
{
    public JsonSettingsStore() : base(DefaultAppDataPath("settings.json")) { }
    public JsonSettingsStore(string path) : base(path) { }

    public PlayerOptions Player => Data.Player;
    public HotkeyOptions Hotkeys => Data.Hotkeys;

    public string? ActiveInstrumentName
    {
        get => Data.ActiveInstrumentName;
        set { Data.ActiveInstrumentName = value; Persist(); }
    }

    public void Save(PlayerOptions player) { Data.Player = player; Persist(); }
    public void Save(HotkeyOptions hotkeys) { Data.Hotkeys = hotkeys; Persist(); }
}
