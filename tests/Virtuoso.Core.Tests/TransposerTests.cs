namespace Virtuoso.Core.Tests;

using Xunit;
using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;

public class TransposerTests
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

    [Fact]
    public void DMajorMelody_TransposesToCMajor()
    {
        var map = DefaultMap();
        // D major scale: D4 E4 F#4 G4 A4 B4 C#5 D5
        var notes = new List<NoteInfo>
        {
            new(62, TimeSpan.Zero, TimeSpan.FromSeconds(1)),         // D4
            new(64, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1)), // E4
            new(66, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(1)), // F#4
            new(67, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(1)), // G4
            new(69, TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(1)), // A4
            new(71, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(1)), // B4
            new(73, TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(1)), // C#5
            new(74, TimeSpan.FromSeconds(7), TimeSpan.FromSeconds(1)), // D5
        };

        var result = Transposer.AutoTranspose(notes, map, "auto", AccidentalPolicy.Skip);
        // Should shift -2 to put D->C, E->D, F#->E (skip), G->F, etc.
        Assert.Equal(-2, result.Semitones);
    }

    [Fact]
    public void AccidentalPolicySkip_DropsAccidentals()
    {
        var map = DefaultMap();
        var notes = new List<NoteInfo>
        {
            new(61, TimeSpan.Zero, TimeSpan.FromSeconds(1)), // C#4
        };
        var result = Transposer.AutoTranspose(notes, map, "0", AccidentalPolicy.Skip);
        Assert.Empty(result.Notes);
    }

    [Fact]
    public void AccidentalPolicyNearest_MapsToClosest()
    {
        var map = DefaultMap();
        var notes = new List<NoteInfo>
        {
            new(61, TimeSpan.Zero, TimeSpan.FromSeconds(1)), // C#4
        };
        var result = Transposer.AutoTranspose(notes, map, "0", AccidentalPolicy.Nearest);
        Assert.Single(result.Notes);
        // C#4 (61) nearest mapped is C4 (60) or D4 (62), both distance 1 — should pick lower (C4)
        Assert.True(result.Notes[0].MidiNote == 60 || result.Notes[0].MidiNote == 62);
    }
}
