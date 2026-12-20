namespace Virtuoso.Core.Tests;

using Xunit;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;

public class MidiReaderTests
{
    [Fact]
    public void TempoChange_AffectsNoteTimings()
    {
        var noteChunk = new TrackChunk();
        using (var manager = noteChunk.ManageNotes())
        {
            manager.Objects.Add(new Note(
                (Melanchall.DryWetMidi.Common.SevenBitNumber)60, 480, 0)
            { Channel = (Melanchall.DryWetMidi.Common.FourBitNumber)0 });
            manager.Objects.Add(new Note(
                (Melanchall.DryWetMidi.Common.SevenBitNumber)62, 480, 480)
            { Channel = (Melanchall.DryWetMidi.Common.FourBitNumber)0 });
            manager.Objects.Add(new Note(
                (Melanchall.DryWetMidi.Common.SevenBitNumber)64, 480, 960)
            { Channel = (Melanchall.DryWetMidi.Common.FourBitNumber)0 });
        }

        // 120 BPM = 500000 us/beat, 60 BPM = 1000000 us/beat
        // SetTempoEvent uses delta time, so second event at delta=480 from first
        var tempoChunk = new TrackChunk(
            new SetTempoEvent(500000),   // tick 0: 120 BPM
            new SetTempoEvent(1000000) { DeltaTime = 480 }  // tick 480: 60 BPM
        );

        var midi = new MidiFile(tempoChunk, noteChunk);
        midi.TimeDivision = new TicksPerQuarterNoteTimeDivision(480);

        var notes = Virtuoso.Core.MidiReader.ReadNotes(midi, []);
        Assert.Equal(3, notes.Count);

        Assert.Equal(TimeSpan.Zero, notes[0].Start);
        // Second note at tick 480, 120 BPM for first 480 ticks: start = 0.5s
        Assert.InRange(notes[1].Start.TotalMilliseconds, 490, 510);
        // Third note at tick 960: 0.5s (120BPM) + 1.0s (60BPM) = 1.5s
        Assert.InRange(notes[2].Start.TotalMilliseconds, 1490, 1510);
    }
}
