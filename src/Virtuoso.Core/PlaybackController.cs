namespace Virtuoso.Core;

using System.Diagnostics;
using Virtuoso.Core.Abstractions;
using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;

public class PlaybackController
{
    private readonly IKeySender _keySender;
    private readonly PlayerOptions _options;
    private readonly Dictionary<int, string> _midiToKey;

    private List<string> _playlist = [];
    private int _currentTrackIndex;
    private List<KeyEvent> _events = [];
    private int _eventIndex;
    private readonly Stopwatch _stopwatch = new();
    private TimeSpan _pauseOffset;

    public PlaybackState State { get; private set; } = PlaybackState.Idle;
    public string? CurrentFile { get; private set; }
    public TimeSpan TotalDuration { get; private set; }
    public bool Loop { get; set; }
    public TimeSpan CurrentTime => _stopwatch.Elapsed + _pauseOffset;
    public event Action<string>? Log;
    public event Action? PlaybackFinished;
    public event Action? TrackChanged;

    public PlaybackController(IKeySender keySender, PlayerOptions options, InstrumentOptions instrument)
    {
        _keySender = keySender;
        _options = options;
        _midiToKey = Transposer.BuildMidiToKeyMap(instrument.Keys);
    }

    public void LoadPlaylist(List<string> files)
    {
        _playlist = files;
        _currentTrackIndex = 0;
        if (_playlist.Count > 0)
            LoadTrack(0);
    }

    private void LoadTrack(int index)
    {
        if (index >= _playlist.Count)
        {
            State = PlaybackState.Idle;
            PlaybackFinished?.Invoke();
            return;
        }

        _currentTrackIndex = index;
        CurrentFile = _playlist[index];
        Log?.Invoke($"Carregando: {Path.GetFileName(CurrentFile)}");

        var midiFile = Melanchall.DryWetMidi.Core.MidiFile.Read(CurrentFile);
        var notes = MidiReader.ReadNotes(midiFile, _options.Tracks);

        var result = Transposer.AutoTranspose(notes, _midiToKey, _options.Transpose, _options.AccidentalPolicy);
        Log?.Invoke($"Transposição: {result.Semitones:+#;-#;0} semitons | {result.CoveragePercent:F1}% das notas aproveitadas");

        _events = EventBuilder.Build(result.Notes, _midiToKey, _options);
        _eventIndex = 0;
        _pauseOffset = TimeSpan.Zero;

        TotalDuration = _events.Count > 0 ? _events[^1].At : TimeSpan.Zero;
        TrackChanged?.Invoke();
    }

    public void Play(CancellationToken ct)
    {
        if (State == PlaybackState.Playing) return;
        State = PlaybackState.Playing;
        _stopwatch.Restart();  // restarts from 0; _pauseOffset holds elapsed time before pause

        while (_eventIndex < _events.Count && !ct.IsCancellationRequested)
        {
            if (State != PlaybackState.Playing)
                return;

            var evt = _events[_eventIndex];
            var targetTime = evt.At - _pauseOffset;

            // Sleep until ~2ms before
            var sleepUntil = targetTime - TimeSpan.FromMilliseconds(2);
            while (_stopwatch.Elapsed < sleepUntil && State == PlaybackState.Playing && !ct.IsCancellationRequested)
                Thread.Sleep(1);

            // Spin-wait for precise timing
            while (_stopwatch.Elapsed < targetTime && State == PlaybackState.Playing && !ct.IsCancellationRequested)
                Thread.SpinWait(10);

            if (State != PlaybackState.Playing || ct.IsCancellationRequested)
                return;

            if (evt.Down)
                _keySender.Down(evt.Key, evt.MidiNote);
            else
                _keySender.Up(evt.Key, evt.MidiNote);

            _eventIndex++;
        }

        if (!ct.IsCancellationRequested && State == PlaybackState.Playing)
        {
            _keySender.ReleaseAll();
            _stopwatch.Stop();
            Next();

            if (Loop && State == PlaybackState.Idle && !ct.IsCancellationRequested)
            {
                Thread.Sleep(1000);
                Play(ct);
            }
        }
    }

    public void Pause()
    {
        if (State != PlaybackState.Playing) return;
        State = PlaybackState.Paused;
        _pauseOffset += _stopwatch.Elapsed;
        _stopwatch.Stop();
        _keySender.ReleaseAll();
        Log?.Invoke("Pausado");
    }

    public void Resume()
    {
        if (State != PlaybackState.Paused) return;
        Log?.Invoke("Retomando...");
        // State stays Paused here — Play() will set it to Playing
    }

    public void Stop()
    {
        State = PlaybackState.Idle;
        _stopwatch.Stop();
        _keySender.ReleaseAll();
        Log?.Invoke("Parado");
    }

    public void Next()
    {
        _keySender.ReleaseAll();
        _stopwatch.Stop();
        if (_currentTrackIndex + 1 < _playlist.Count)
        {
            LoadTrack(_currentTrackIndex + 1);
            State = PlaybackState.Idle;
            if (Loop)
            {
                Log?.Invoke("Próxima música (auto)...");
            }
            else
            {
                Log?.Invoke("Próxima música. Pressione Play para continuar.");
            }
        }
        else
        {
            LoadTrack(0);
            State = PlaybackState.Idle;
            if (Loop)
            {
                Log?.Invoke("Reiniciando playlist (loop)...");
            }
            else
            {
                Log?.Invoke("Fim da playlist. Pressione Play para repetir.");
                PlaybackFinished?.Invoke();
            }
        }
    }
}
