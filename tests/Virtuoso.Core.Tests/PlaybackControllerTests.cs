namespace Virtuoso.Core.Tests;

using Xunit;
using Virtuoso.Core.Abstractions;
using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;

public class PlaybackControllerTests : IDisposable
{
    private readonly FakeKeySender _sender = new();
    private readonly PlayerOptions _opts;
    private readonly InstrumentOptions _instrument;
    private readonly string _samplePath;

    public PlaybackControllerTests()
    {
        _instrument = new InstrumentOptions
        {
            Name = "Test",
            Keys = new Dictionary<string, string>
            {
                ["C4"] = "A", ["D4"] = "S", ["E4"] = "D", ["F4"] = "F",
                ["G4"] = "G", ["A4"] = "H", ["B4"] = "J", ["C5"] = "K"
            }
        };
        _opts = new PlayerOptions { Mode = PlayMode.Tap, TapDurationMs = 50, Speed = 1.0, Transpose = "0" };

        _samplePath = Path.Combine(Path.GetTempPath(), "virtuoso-test-sample.mid");
        var midi = SampleGenerator.GenerateBrilhaBrilha();
        midi.Write(_samplePath, overwriteFile: true);
    }

    public void Dispose()
    {
        if (File.Exists(_samplePath)) File.Delete(_samplePath);
    }

    [Fact]
    public void InitialState_IsIdle()
    {
        using var ctrl = new PlaybackController(_sender, _opts, _instrument);
        Assert.Equal(PlaybackState.Idle, ctrl.State);
    }

    [Fact]
    public void Play_ChangesStateToPlaying()
    {
        using var ctrl = new PlaybackController(_sender, _opts, _instrument);
        ctrl.LoadPlaylist([_samplePath]);

        var stateChanged = new ManualResetEventSlim();
        ctrl.StateChanged += s => { if (s == PlaybackState.Playing) stateChanged.Set(); };

        ctrl.Play();
        Assert.True(stateChanged.Wait(2000), "Should transition to Playing");
    }

    [Fact]
    public void PauseResume_WorksCorrectly()
    {
        using var ctrl = new PlaybackController(_sender, _opts, _instrument);
        ctrl.LoadPlaylist([_samplePath]);

        var paused = new ManualResetEventSlim();
        var resumed = new ManualResetEventSlim();
        ctrl.StateChanged += s =>
        {
            if (s == PlaybackState.Paused) paused.Set();
            if (s == PlaybackState.Playing && paused.IsSet) resumed.Set();
        };

        ctrl.Play();
        Thread.Sleep(200);
        ctrl.Pause();
        Assert.True(paused.Wait(2000), "Should pause");

        ctrl.Resume();
        Assert.True(resumed.Wait(2000), "Should resume");
    }

    [Fact]
    public void Stop_ReturnsToIdle()
    {
        using var ctrl = new PlaybackController(_sender, _opts, _instrument);
        ctrl.LoadPlaylist([_samplePath]);

        var idle = new ManualResetEventSlim();
        var wasPlaying = false;
        ctrl.StateChanged += s =>
        {
            if (s == PlaybackState.Playing) wasPlaying = true;
            if (s == PlaybackState.Idle && wasPlaying) idle.Set();
        };

        ctrl.Play();
        Thread.Sleep(200);
        ctrl.Stop();
        Assert.True(idle.Wait(2000), "Should return to Idle");
    }

    [Fact]
    public void TogglePlayPause_Toggles()
    {
        using var ctrl = new PlaybackController(_sender, _opts, _instrument);
        ctrl.LoadPlaylist([_samplePath]);

        var playing = new ManualResetEventSlim();
        var paused = new ManualResetEventSlim();
        ctrl.StateChanged += s =>
        {
            if (s == PlaybackState.Playing) playing.Set();
            if (s == PlaybackState.Paused) paused.Set();
        };

        ctrl.TogglePlayPause();
        Assert.True(playing.Wait(2000));

        ctrl.TogglePlayPause();
        Assert.True(paused.Wait(2000));
    }

    [Fact]
    public void KeyPressed_FiresEvents()
    {
        using var ctrl = new PlaybackController(_sender, _opts, _instrument);
        ctrl.LoadPlaylist([_samplePath]);

        var keyPressed = new ManualResetEventSlim();
        ctrl.KeyPressed += (key, note) => keyPressed.Set();

        ctrl.Play();
        Assert.True(keyPressed.Wait(5000), "Should fire KeyPressed event");
    }
}
