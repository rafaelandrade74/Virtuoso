namespace Virtuoso.UI.Services;

using Virtuoso.Core;
using Virtuoso.Core.Abstractions;
using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;
using Virtuoso.Core.Persistence;

public class AppState : IDisposable
{
    private readonly IKeySender _keySender;
    public ISettingsStore Settings { get; }
    public IProfileStore Profiles { get; }
    public ILibraryStore Library { get; }

    private PlaybackController? _controller;
    private InstrumentOptions _activeInstrument;
    private List<LibraryEntry> _playlistEntries = [];

    public PlaybackController? Controller => _controller;
    public InstrumentOptions ActiveInstrument => _activeInstrument;
    public LibraryEntry? CurrentEntry { get; private set; }

    public event Action? StateChanged;

    public AppState(IKeySender keySender, ISettingsStore settings, IProfileStore profiles, ILibraryStore library)
    {
        _keySender = keySender;
        Settings = settings;
        Profiles = profiles;
        Library = library;
        if (profiles.Instruments.Count == 0)
        {
            foreach (var inst in DefaultInstruments())
                profiles.Add(inst);
        }

        var savedName = settings.ActiveInstrumentName;
        _activeInstrument = (savedName != null
            ? profiles.Instruments.FirstOrDefault(i => i.Name == savedName)
            : null) ?? profiles.Instruments[0];
    }

    public void SetInstrument(InstrumentOptions instrument)
    {
        _activeInstrument = instrument;
        Settings.ActiveInstrumentName = instrument.Name;
        RecreateController();
        NotifyStateChanged();
    }

    public void Load(LibraryEntry entry)
    {
        _playlistEntries = [entry];
        CurrentEntry = entry;
        RecreateController();
        _controller!.CountdownSeconds = Settings.Player.StartDelaySeconds;
        _controller!.LoadPlaylist([entry.FilePath]);

        entry.LastPlayedAt = DateTime.UtcNow;
        Library.Update(entry);
        NotifyStateChanged();
    }

    public void LoadAll(IEnumerable<LibraryEntry> entries)
    {
        _playlistEntries = entries.ToList();
        if (_playlistEntries.Count == 0) return;
        CurrentEntry = _playlistEntries[0];
        RecreateController();
        _controller!.CountdownSeconds = Settings.Player.StartDelaySeconds;
        _controller!.LoadPlaylist(_playlistEntries.Select(e => e.FilePath).ToList());
        NotifyStateChanged();
    }

    private void RecreateController()
    {
        _controller?.Dispose();
        _controller = new PlaybackController(_keySender, Settings.Player, _activeInstrument);
        _controller.StateChanged += _ => NotifyStateChanged();
        _controller.TrackChanged += () =>
        {
            var file = _controller.CurrentFile;
            if (file != null)
            {
                var entry = _playlistEntries.FirstOrDefault(e => e.FilePath == file);
                if (entry != null)
                    CurrentEntry = entry;
            }
            NotifyStateChanged();
        };
        _controller.PositionChanged += _ => NotifyStateChanged();
        _controller.Log += msg => LastLog = msg;
    }

    public string? LastLog { get; private set; }

    private static List<InstrumentOptions> DefaultInstruments() =>
    [
        new()
        {
            Name = "Piano 15 teclas (só naturais)",
            Keys = new Dictionary<string, string>
            {
                ["C4"] = "A", ["D4"] = "S", ["E4"] = "D", ["F4"] = "F", ["G4"] = "G", ["A4"] = "H", ["B4"] = "J",
                ["C5"] = "Q", ["D5"] = "W", ["E5"] = "E", ["F5"] = "R", ["G5"] = "T", ["A5"] = "Y", ["B5"] = "U",
                ["C6"] = "I"
            }
        },
        new()
        {
            Name = "Piano 3 oitavas (cromático)",
            Keys = new Dictionary<string, string>
            {
                ["C3"] = ",", ["C#3"] = "L", ["D3"] = ".", ["D#3"] = ";", ["E3"] = "/",
                ["F3"] = "O", ["F#3"] = "-", ["G3"] = "P", ["G#3"] = "[", ["A3"] = "=", ["A#3"] = "]", ["B3"] = "\\",
                ["C4"] = "Z", ["C#4"] = "S", ["D4"] = "X", ["D#4"] = "D", ["E4"] = "C",
                ["F4"] = "V", ["F#4"] = "G", ["G4"] = "B", ["G#4"] = "H", ["A4"] = "N", ["A#4"] = "J", ["B4"] = "M",
                ["C5"] = "Q", ["C#5"] = "D2", ["D5"] = "W", ["D#5"] = "D3", ["E5"] = "E",
                ["F5"] = "R", ["F#5"] = "D5", ["G5"] = "T", ["G#5"] = "D6", ["A5"] = "Y", ["A#5"] = "D7", ["B5"] = "U",
                ["C6"] = "I"
            }
        }
    ];

    private void NotifyStateChanged() => StateChanged?.Invoke();

    public void Dispose() => _controller?.Dispose();
}
