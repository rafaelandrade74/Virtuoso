namespace Virtuoso.Core.Persistence;

using Virtuoso.Core.Configuration;

public interface ISettingsStore
{
    PlayerOptions Player { get; }
    HotkeyOptions Hotkeys { get; }
    void Save(PlayerOptions player);
    void Save(HotkeyOptions hotkeys);
    void Reload();
}
