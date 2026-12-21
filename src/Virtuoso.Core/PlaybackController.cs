namespace Virtuoso.Core;

using System.Collections.Concurrent;
using System.Diagnostics;
using Virtuoso.Core.Abstractions;
using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;

public class PlaybackController : IDisposable
{
    private readonly IKeySender _keySender;
    private readonly PlayerOptions _defaults;
    private readonly InstrumentOptions _instrument;
    private readonly Dictionary<int, string> _midiToKey;
    private readonly TimeProvider _time;

    private List<string> _playlist = [];
    private int _currentTrackIndex;
    private List<KeyEvent> _events = [];
    private int _eventIndex;
    private long _startTimestamp;
    private TimeSpan _pauseOffset;
    private readonly object _stateLock = new();
    private volatile PlaybackState _state = PlaybackState.Idle;
    private volatile bool _disposed;

    private readonly Thread _worker;
    private readonly ManualResetEventSlim _wake = new(false);
    private readonly ConcurrentQueue<Command> _commands = new();

    private long _lastPositionTick;
    private const long PositionIntervalTicks = TimeSpan.TicksPerSecond / 10;

    public PlaybackState State
    {
        get => _state;
        private set
        {
            if (_state == value) return;
            _state = value;
            StateChanged?.Invoke(value);
        }
    }

    public string? CurrentFile { get; private set; }
    public TimeSpan TotalDuration { get; private set; }
    public bool Loop { get; set; }
    public int CountdownSeconds { get; set; } = 3;

    public TimeSpan CurrentTime
    {
        get
        {
            if (_state == PlaybackState.Playing)
                return _time.GetElapsedTime(_startTimestamp) + _pauseOffset;
            return _pauseOffset;
        }
    }

    public event Action<PlaybackState>? StateChanged;
    public event Action? TrackChanged;
    public event Action<TimeSpan>? PositionChanged;
    public event Action<string, int>? KeyPressed;
    public event Action<string, int>? KeyReleased;
    public event Action<string>? Log;
    public event Action? PlaybackFinished;

    public PlaybackController(IKeySender keySender, PlayerOptions options, InstrumentOptions instrument)
        : this(keySender, options, instrument, TimeProvider.System) { }

    public PlaybackController(IKeySender keySender, PlayerOptions options, InstrumentOptions instrument, TimeProvider time)
    {
        _keySender = keySender;
        _defaults = options;
        _instrument = instrument;
        _midiToKey = Transposer.BuildMidiToKeyMap(instrument.Keys);
        _time = time;

        _worker = new Thread(WorkerLoop)
        {
            IsBackground = true,
            Name = "VirtuosoPlayback",
            Priority = ThreadPriority.AboveNormal
        };
        _worker.Start();
    }

    private enum Command { Play, Pause, Resume, TogglePlayPause, Stop, Next, Previous, Arm, StartCountdown }

    public void Arm() => Enqueue(Command.Arm);
    public void Play() => Enqueue(Command.Play);
    public void Pause() => Enqueue(Command.Pause);
    public void Resume() => Enqueue(Command.Resume);
    public void TogglePlayPause() => Enqueue(Command.TogglePlayPause);
    public void Stop() => Enqueue(Command.Stop);
    public void Next() => Enqueue(Command.Next);
    public void Previous() => Enqueue(Command.Previous);
    public void StartCountdown() => Enqueue(Command.StartCountdown);

    private void Enqueue(Command cmd)
    {
        _commands.Enqueue(cmd);
        _wake.Set();
    }

    public void LoadPlaylist(List<string> files)
    {
        lock (_stateLock)
        {
            _playlist = new List<string>(files);
            _currentTrackIndex = 0;
            if (_playlist.Count > 0)
                LoadTrack(0);
        }
    }

    public void LoadPlaylist(List<string> files, TrackOptions options)
    {
        lock (_stateLock)
        {
            ApplyTrackOptions(options);
            LoadPlaylist(files);
        }
    }

    private void ApplyTrackOptions(TrackOptions opts)
    {
        _defaults.Tracks = opts.Tracks;
        _defaults.Transpose = opts.Transpose;
        _defaults.Speed = opts.Speed;
        _defaults.Mode = opts.Mode;
        _defaults.AccidentalPolicy = opts.AccidentalPolicy;
    }

    private void LoadTrack(int index)
    {
        if (index < 0 || index >= _playlist.Count)
        {
            State = PlaybackState.Idle;
            PlaybackFinished?.Invoke();
            return;
        }

        _currentTrackIndex = index;
        CurrentFile = _playlist[index];
        Log?.Invoke($"Carregando: {Path.GetFileName(CurrentFile)}");

        var midiFile = Melanchall.DryWetMidi.Core.MidiFile.Read(CurrentFile);
        var notes = MidiReader.ReadNotes(midiFile, _defaults.Tracks);

        var result = Transposer.AutoTranspose(notes, _midiToKey, _defaults.Transpose, _defaults.AccidentalPolicy);
        Log?.Invoke($"Transposição: {result.Semitones:+#;-#;0} semitons | {result.CoveragePercent:F1}% das notas aproveitadas");

        Log?.Invoke($"Notas lidas: {notes.Count} | Após transposição: {result.Notes.Count} | Teclas mapeadas: {_midiToKey.Count}");

        _events = EventBuilder.Build(result.Notes, _midiToKey, _defaults);
        _eventIndex = 0;
        _pauseOffset = TimeSpan.Zero;

        Log?.Invoke($"Eventos gerados: {_events.Count}");
        TotalDuration = _events.Count > 0 ? _events[^1].At : TimeSpan.Zero;
        TrackChanged?.Invoke();
    }

    private void WorkerLoop()
    {
        while (!_disposed)
        {
            ProcessCommands();

            if (_state == PlaybackState.Playing)
            {
                RunPlayback();
            }
            else
            {
                _wake.Wait(200);
                _wake.Reset();
            }
        }
    }

    private void ProcessCommands()
    {
        while (_commands.TryDequeue(out var cmd))
        {
            switch (cmd)
            {
                case Command.Arm:
                    if (_state == PlaybackState.Idle)
                    {
                        State = PlaybackState.Armed;
                        Log?.Invoke("Armado — aguardando hotkey");
                    }
                    break;

                case Command.StartCountdown:
                    if (_state == PlaybackState.Armed)
                    {
                        DoCountdown();
                    }
                    break;

                case Command.Play:
                    if (_state is PlaybackState.Idle or PlaybackState.Armed)
                    {
                        BeginPlayback();
                    }
                    else if (_state == PlaybackState.Paused)
                    {
                        DoResume();
                    }
                    break;

                case Command.TogglePlayPause:
                    if (_state is PlaybackState.Idle or PlaybackState.Armed)
                    {
                        BeginPlayback();
                    }
                    else if (_state == PlaybackState.Playing)
                    {
                        DoPause();
                    }
                    else if (_state == PlaybackState.Paused)
                    {
                        DoResume();
                    }
                    break;

                case Command.Pause:
                    if (_state == PlaybackState.Playing)
                        DoPause();
                    break;

                case Command.Resume:
                    if (_state == PlaybackState.Paused)
                        DoResume();
                    break;

                case Command.Stop:
                    DoStop();
                    break;

                case Command.Next:
                    DoNext();
                    break;

                case Command.Previous:
                    DoPrevious();
                    break;
            }
        }
    }

    private void DoCountdown()
    {
        State = PlaybackState.CountingDown;
        Log?.Invoke($"Iniciando em {CountdownSeconds}s...");
        for (int i = CountdownSeconds; i > 0; i--)
        {
            if (_state != PlaybackState.CountingDown) return;
            Log?.Invoke($"{i}...");
            Thread.Sleep(1000);
            ProcessCommands();
        }
        if (_state == PlaybackState.CountingDown)
            BeginPlayback();
    }

    private void BeginPlayback()
    {
        if (_events.Count == 0)
        {
            Log?.Invoke("Nenhum evento para tocar.");
            State = PlaybackState.Idle;
            return;
        }
        _startTimestamp = _time.GetTimestamp();
        State = PlaybackState.Playing;
        Log?.Invoke("Tocando!");
    }

    private void DoPause()
    {
        _pauseOffset += _time.GetElapsedTime(_startTimestamp);
        _keySender.ReleaseAll();
        State = PlaybackState.Paused;
        Log?.Invoke("Pausado");
    }

    private void DoResume()
    {
        _startTimestamp = _time.GetTimestamp();
        State = PlaybackState.Playing;
        Log?.Invoke("Retomando...");
    }

    private void DoStop()
    {
        _keySender.ReleaseAll();
        _pauseOffset = TimeSpan.Zero;
        _eventIndex = 0;
        State = PlaybackState.Idle;
        Log?.Invoke("Parado");
    }

    private void DoNext()
    {
        _keySender.ReleaseAll();
        _pauseOffset = TimeSpan.Zero;
        if (_currentTrackIndex + 1 < _playlist.Count)
        {
            LoadTrack(_currentTrackIndex + 1);
            State = PlaybackState.Idle;
            Log?.Invoke("Próxima música.");
        }
        else if (Loop && _playlist.Count > 0)
        {
            LoadTrack(0);
            State = PlaybackState.Idle;
            Log?.Invoke("Reiniciando playlist (loop)...");
        }
        else
        {
            LoadTrack(0);
            State = PlaybackState.Idle;
            Log?.Invoke("Fim da playlist.");
            PlaybackFinished?.Invoke();
        }
    }

    private void DoPrevious()
    {
        _keySender.ReleaseAll();
        _pauseOffset = TimeSpan.Zero;
        if (CurrentTime > TimeSpan.FromSeconds(3) || _currentTrackIndex == 0)
        {
            _eventIndex = 0;
            Log?.Invoke("Reiniciando música.");
        }
        else
        {
            LoadTrack(_currentTrackIndex - 1);
            Log?.Invoke("Música anterior.");
        }
        State = PlaybackState.Idle;
    }

    private void RunPlayback()
    {
        while (_eventIndex < _events.Count)
        {
            if (_state != PlaybackState.Playing || _disposed)
                return;

            ProcessCommands();
            if (_state != PlaybackState.Playing)
                return;

            var evt = _events[_eventIndex];
            var targetTime = evt.At;
            var current = CurrentTime;

            if (current < targetTime)
            {
                var remaining = targetTime - current;
                if (remaining > TimeSpan.FromMilliseconds(2))
                {
                    Thread.Sleep(1);
                    EmitPosition();
                    return;
                }
                while (CurrentTime < targetTime)
                {
                    if (_state != PlaybackState.Playing || _disposed) return;
                    Thread.SpinWait(10);
                }
            }

            if (_state != PlaybackState.Playing || _disposed) return;

            if (evt.Down)
            {
                _keySender.Down(evt.Key, evt.MidiNote);
                KeyPressed?.Invoke(evt.Key, evt.MidiNote);
            }
            else
            {
                _keySender.Up(evt.Key, evt.MidiNote);
                KeyReleased?.Invoke(evt.Key, evt.MidiNote);
            }

            _eventIndex++;
            EmitPosition();
        }

        if (_state == PlaybackState.Playing)
        {
            _keySender.ReleaseAll();
            DoNext();
            if (Loop && _state == PlaybackState.Idle && _playlist.Count > 0)
            {
                Thread.Sleep(500);
                BeginPlayback();
            }
        }
    }

    private void EmitPosition()
    {
        var now = _time.GetTimestamp();
        if (now - _lastPositionTick >= PositionIntervalTicks)
        {
            _lastPositionTick = now;
            PositionChanged?.Invoke(CurrentTime);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _wake.Set();
        _keySender.ReleaseAll();
        _worker.Join(2000);
        _wake.Dispose();
    }
}
