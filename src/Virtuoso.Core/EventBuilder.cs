namespace Virtuoso.Core;

using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;

public static class EventBuilder
{
    private static readonly TimeSpan MinGap = TimeSpan.FromMilliseconds(10);

    public static List<KeyEvent> Build(
        List<NoteInfo> notes,
        Dictionary<int, string> midiToKey,
        PlayerOptions options)
    {
        if (notes.Count == 0)
            return [];

        double speed = options.Speed > 0 ? options.Speed : 1.0;
        var chordWindow = TimeSpan.FromMilliseconds(options.ChordWindowMs);
        var tapDuration = TimeSpan.FromMilliseconds(options.TapDurationMs);

        var rawEvents = new List<(TimeSpan at, string key, bool down, int midi, int noteIndex)>();

        for (int i = 0; i < notes.Count; i++)
        {
            var note = notes[i];
            if (!midiToKey.TryGetValue(note.MidiNote, out var key))
                continue;

            var start = TimeSpan.FromTicks((long)(note.Start.Ticks / speed));
            var duration = options.Mode == PlayMode.Tap
                ? tapDuration
                : TimeSpan.FromTicks((long)(note.Duration.Ticks / speed));

            var end = start + duration;

            rawEvents.Add((start, key, true, note.MidiNote, i));
            rawEvents.Add((end, key, false, note.MidiNote, i));
        }

        // Group into chords by snapping starts within window
        rawEvents.Sort((a, b) =>
        {
            int cmp = a.at.CompareTo(b.at);
            if (cmp != 0) return cmp;
            cmp = a.down.CompareTo(b.down); // ups before downs at same time
            return cmp != 0 ? cmp : string.Compare(a.key, b.key, StringComparison.Ordinal);
        });

        // Snap chord starts: group consecutive downs within chordWindow
        var downs = rawEvents.Where(e => e.down).OrderBy(e => e.at).ToList();
        if (downs.Count > 0)
        {
            var groups = new List<List<int>> { new() { 0 } };
            for (int i = 1; i < downs.Count; i++)
            {
                if (downs[i].at - downs[groups[^1][0]].at <= chordWindow)
                    groups[^1].Add(i);
                else
                    groups.Add([i]);
            }

            foreach (var group in groups)
            {
                var chordTime = downs[group[0]].at;
                foreach (var idx in group)
                {
                    var d = downs[idx];
                    downs[idx] = (chordTime, d.key, d.down, d.midi, d.noteIndex);
                }
            }

            // Rebuild rawEvents with snapped downs
            var downsByIndex = downs.ToDictionary(d => d.noteIndex);
            for (int i = 0; i < rawEvents.Count; i++)
            {
                var e = rawEvents[i];
                if (e.down && downsByIndex.TryGetValue(e.noteIndex, out var snapped))
                {
                    rawEvents[i] = snapped;
                    // Also adjust the corresponding up
                    var duration2 = e.at + (rawEvents.First(x => !x.down && x.noteIndex == e.noteIndex).at - e.at);
                    // Actually let's keep the up at same relative position
                }
            }
        }

        // Remove duplicate keys within same chord
        var events = new List<KeyEvent>();
        var grouped = rawEvents
            .GroupBy(e => (e.at, e.down))
            .OrderBy(g => g.Key.at)
            .ThenBy(g => g.Key.down ? 1 : 0);

        var seenInChord = new HashSet<string>();
        foreach (var group in grouped)
        {
            seenInChord.Clear();
            foreach (var e in group.OrderBy(x => x.key))
            {
                if (group.Key.down && !seenInChord.Add(e.key))
                    continue;
                events.Add(new KeyEvent(e.at, e.key, e.down, e.midi));
            }
        }

        // Sort final events
        events.Sort((a, b) =>
        {
            int cmp = a.At.CompareTo(b.At);
            if (cmp != 0) return cmp;
            cmp = a.Down.CompareTo(b.Down); // ups first (false < true)
            return cmp != 0 ? cmp : string.Compare(a.Key, b.Key, StringComparison.Ordinal);
        });

        // Ensure same key: up before next down with at least MinGap
        EnsureUpBeforeDown(events);

        return events;
    }

    private static void EnsureUpBeforeDown(List<KeyEvent> events)
    {
        var lastDown = new Dictionary<string, int>(); // key -> index of last down event

        for (int i = 0; i < events.Count; i++)
        {
            var e = events[i];
            if (e.Down)
            {
                if (lastDown.TryGetValue(e.Key, out int prevDownIdx))
                {
                    // Find the up for the previous down
                    int upIdx = -1;
                    for (int j = prevDownIdx + 1; j < i; j++)
                    {
                        if (!events[j].Down && events[j].Key == e.Key)
                        {
                            upIdx = j;
                            break;
                        }
                    }

                    if (upIdx < 0)
                    {
                        // No up found, insert one
                        var upTime = e.At - MinGap;
                        if (upTime < events[prevDownIdx].At + MinGap)
                            upTime = events[prevDownIdx].At + MinGap;

                        events.Insert(i, new KeyEvent(upTime, e.Key, false, e.MidiNote));
                        i++; // skip the inserted event
                    }
                    else if (events[upIdx].At > e.At - MinGap)
                    {
                        // Up is too close to next down, move it earlier
                        var newUpTime = e.At - MinGap;
                        events[upIdx] = events[upIdx] with { At = newUpTime };
                    }
                }
                lastDown[e.Key] = i;
            }
        }
    }
}
