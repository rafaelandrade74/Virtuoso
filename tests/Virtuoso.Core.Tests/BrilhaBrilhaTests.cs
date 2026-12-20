namespace Virtuoso.Core.Tests;

using Xunit;
using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;

public class BrilhaBrilhaTests
{
    private static Dictionary<int, string> DefaultMap()
    {
        var keys = new Dictionary<string, string>
        {
            ["C4"] = "A", ["D4"] = "S", ["E4"] = "D", ["F4"] = "F", ["G4"] = "G",
            ["A4"] = "H", ["B4"] = "J", ["C5"] = "Q", ["D5"] = "W", ["E5"] = "E",
            ["F5"] = "R", ["G5"] = "T", ["A5"] = "Y", ["B5"] = "U", ["C6"] = "I"
        };
        return Transposer.BuildMidiToKeyMap(keys);
    }

    private static readonly string[] ExpectedSequence =
    [
        "A","A","G","G","H","H","G",
        "F","F","D","D","S","S","A",
        "G","G","F","F","D","D","S",
        "G","G","F","F","D","D","S",
        "A","A","G","G","H","H","G",
        "F","F","D","D","S","S","A"
    ];

    [Fact]
    public void TransposeIsZero_And100PercentCoverage()
    {
        var midi = SampleGenerator.GenerateBrilhaBrilha();
        var map = DefaultMap();
        var notes = MidiReader.ReadNotes(midi, []);

        var result = Transposer.AutoTranspose(notes, map, "auto", AccidentalPolicy.Skip);
        Assert.Equal(0, result.Semitones);
        Assert.Equal(100.0, result.CoveragePercent);
    }

    [Fact]
    public void KeySequenceMatchesExpected()
    {
        var midi = SampleGenerator.GenerateBrilhaBrilha();
        var map = DefaultMap();
        var notes = MidiReader.ReadNotes(midi, []);
        var result = Transposer.AutoTranspose(notes, map, "auto", AccidentalPolicy.Skip);
        var opts = new PlayerOptions { Mode = PlayMode.Tap, TapDurationMs = 30, ChordWindowMs = 15 };
        var events = EventBuilder.Build(result.Notes, map, opts);

        var downKeys = events.Where(e => e.Down).Select(e => e.Key).ToList();
        Assert.Equal(ExpectedSequence, downKeys);
    }

    [Fact]
    public void TotalDuration_Is28Point8Seconds()
    {
        // 6 groups × 8 beats = 48 beats at 100 BPM = 28.8 seconds
        var midi = SampleGenerator.GenerateBrilhaBrilha();
        var notes = MidiReader.ReadNotes(midi, []);

        // The last note ends at the start of the last note + its duration
        // Last group ends at 48 beats = 28.8s. Last note starts at 46 beats (the half note).
        // We check total span from first to last note end
        var lastNote = notes[^1];
        var totalEnd = lastNote.Start + lastNote.Duration;
        // 48 beats at 100 BPM = 28.8s, but the last note has 95% of 2 beats duration
        // 48 * 0.6 = 28.8s for start of would-be-next note
        // Last note starts at beat 46, duration = 2 * 0.95 = 1.9 beats = 1.14s
        // So total = 46 * 0.6 + 1.14 = 27.6 + 1.14 = 28.74s
        // Actually total musical duration = 48 beats * 60/100 = 28.8s
        Assert.InRange(totalEnd.TotalSeconds, 28.7, 28.8);
    }

    [Fact]
    public void SeventhNoteOfEachGroup_StartsAtCorrectTime()
    {
        var midi = SampleGenerator.GenerateBrilhaBrilha();
        var map = DefaultMap();
        var notes = MidiReader.ReadNotes(midi, []);

        // Each group has 7 notes, group spans 8 beats
        // 7th note of group 0 starts at beat 6 (0-indexed)
        // At 100 BPM, 1 beat = 0.6s
        // Beat 6 = 3.6s, beat 14 = 8.4s (group 1, 7th note), etc.
        // The 7th note is a half note (2 beats = 1.2s)
        // The next group starts 2 beats later at beat 8

        for (int g = 0; g < 6; g++)
        {
            int noteIdx = g * 7 + 6; // 7th note (0-indexed = 6)
            var note = notes[noteIdx];
            double expectedStartBeat = g * 8 + 6;
            double expectedStartSec = expectedStartBeat * 0.6;

            Assert.InRange(note.Start.TotalSeconds, expectedStartSec - 0.001, expectedStartSec + 0.001);

            // Next note (if exists) starts 2 beats later
            if (noteIdx + 1 < notes.Count)
            {
                var nextNote = notes[noteIdx + 1];
                double gap = (nextNote.Start - note.Start).TotalSeconds;
                Assert.InRange(gap, 1.199, 1.201); // 2 beats = 1.2s
            }
        }
    }
}
