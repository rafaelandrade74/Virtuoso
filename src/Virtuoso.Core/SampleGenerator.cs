namespace Virtuoso.Core;

using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;

public static class SampleGenerator
{
    public static MidiFile GenerateBrilhaBrilha()
    {
        int[] degreeToNote = [0, 60, 62, 64, 65, 67, 69, 71];

        int[][] groups =
        [
            [1, 1, 5, 5, 6, 6, 5],
            [4, 4, 3, 3, 2, 2, 1],
            [5, 5, 4, 4, 3, 3, 2],
            [5, 5, 4, 4, 3, 3, 2],
            [1, 1, 5, 5, 6, 6, 5],
            [4, 4, 3, 3, 2, 2, 1],
        ];

        const int ppq = 480;
        const int quarterTicks = ppq;
        const int halfTicks = ppq * 2;
        const double breathFactor = 0.95;
        const int velocity = 80;

        var noteEvents = new List<(long startTick, int note, long durationTicks)>();

        long currentTick = 0;
        foreach (var group in groups)
        {
            for (int i = 0; i < group.Length; i++)
            {
                int noteMidi = degreeToNote[group[i]];
                bool isLast = i == 6;
                long fullDuration = isLast ? halfTicks : quarterTicks;
                long actualDuration = (long)(fullDuration * breathFactor);

                noteEvents.Add((currentTick, noteMidi, actualDuration));
                currentTick += fullDuration;
            }
        }

        // Build note track chunk with explicit scope for notes manager
        var noteChunk = new TrackChunk();
        using (var notesManager = noteChunk.ManageNotes())
        {
            foreach (var (start, note, dur) in noteEvents)
            {
                notesManager.Objects.Add(new Note(
                    (Melanchall.DryWetMidi.Common.SevenBitNumber)note,
                    dur, start)
                {
                    Velocity = (Melanchall.DryWetMidi.Common.SevenBitNumber)velocity,
                    Channel = (Melanchall.DryWetMidi.Common.FourBitNumber)0
                });
            }
        }

        // Tempo/conductor track: 100 BPM = 600000 us per quarter note
        var tempoChunk = new TrackChunk(
            new SequenceTrackNameEvent("Melodia"),
            new SetTempoEvent(600000)
        );

        var midiFile = new MidiFile(tempoChunk, noteChunk);
        midiFile.TimeDivision = new TicksPerQuarterNoteTimeDivision((short)ppq);

        return midiFile;
    }
}
