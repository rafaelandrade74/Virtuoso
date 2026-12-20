namespace Virtuoso.Core.Tests;

using Xunit;
using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;

public class EventBuilderTests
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
    public void SameKeyRepeated_InsertsUpBeforeNextDown()
    {
        var map = DefaultMap();
        var opts = new PlayerOptions { Mode = PlayMode.Sustain, ChordWindowMs = 15 };
        // Two C4 notes overlapping
        var notes = new List<NoteInfo>
        {
            new(60, TimeSpan.Zero, TimeSpan.FromMilliseconds(500)),
            new(60, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(500)),
        };

        var events = EventBuilder.Build(notes, map, opts);
        // Find the two DOWN A events
        var downs = events.Where(e => e.Down && e.Key == "A").ToList();
        Assert.Equal(2, downs.Count);

        // Between first down and second down, there must be an UP A
        var firstDownTime = downs[0].At;
        var secondDownTime = downs[1].At;
        var upsBetween = events.Where(e => !e.Down && e.Key == "A" && e.At > firstDownTime && e.At < secondDownTime).ToList();
        Assert.NotEmpty(upsBetween);
    }

    [Fact]
    public void ChordGrouping_RemovesDuplicateKeys()
    {
        var map = DefaultMap();
        var opts = new PlayerOptions { Mode = PlayMode.Tap, TapDurationMs = 30, ChordWindowMs = 50 };
        // Two C4 notes at nearly the same time
        var notes = new List<NoteInfo>
        {
            new(60, TimeSpan.Zero, TimeSpan.FromMilliseconds(100)),
            new(60, TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(100)),
        };

        var events = EventBuilder.Build(notes, map, opts);
        var downs = events.Where(e => e.Down && e.Key == "A").ToList();
        // Within chord window, duplicate key should be removed
        // We get at most one down at time 0
        var downsAtZero = downs.Where(e => e.At == TimeSpan.Zero).ToList();
        Assert.Single(downsAtZero);
    }
}
