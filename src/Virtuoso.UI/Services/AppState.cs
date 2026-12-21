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
        _activeInstrument = profiles.Instruments.Count > 0
            ? profiles.Instruments[^1]
            : new InstrumentOptions { Name = "Padrão", Keys = new() };
    }

    public void SetInstrument(InstrumentOptions instrument)
    {
        _activeInstrument = instrument;
        RecreateController();
        NotifyStateChanged();
    }

    public void Play(LibraryEntry entry)
    {
        CurrentEntry = entry;
        RecreateController();
        _controller!.LoadPlaylist([entry.FilePath]);
        _controller.Play();

        entry.LastPlayedAt = DateTime.UtcNow;
        Library.Update(entry);
        NotifyStateChanged();
    }

    public void PlayAll(IEnumerable<LibraryEntry> entries)
    {
        var list = entries.ToList();
        if (list.Count == 0) return;
        CurrentEntry = list[0];
        RecreateController();
        _controller!.LoadPlaylist(list.Select(e => e.FilePath).ToList());
        _controller.Play();
        NotifyStateChanged();
    }

    private void RecreateController()
    {
        _controller?.Dispose();
        _controller = new PlaybackController(_keySender, Settings.Player, _activeInstrument);
        _controller.StateChanged += _ => NotifyStateChanged();
        _controller.TrackChanged += () => NotifyStateChanged();
        _controller.PositionChanged += _ => NotifyStateChanged();
        _controller.Log += msg => LastLog = msg;
    }

    public string? LastLog { get; private set; }

    private void NotifyStateChanged() => StateChanged?.Invoke();

    public void Dispose() => _controller?.Dispose();
}
