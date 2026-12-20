namespace Virtuoso.Core;

using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;

public class TransposeResult
{
    public required List<NoteInfo> Notes { get; init; }
    public int Semitones { get; init; }
    public double CoveragePercent { get; init; }
}

public record TransposeOption(int Semitones, double CoveragePercent, int MappedNotes);

public static class Transposer
{
    public static TransposeResult AutoTranspose(
        List<NoteInfo> notes,
        Dictionary<int, string> midiToKey,
        string transposeSetting,
        AccidentalPolicy accidentalPolicy)
    {
        if (notes.Count == 0)
            return new TransposeResult { Notes = [], Semitones = 0, CoveragePercent = 100 };

        int semitones;
        if (transposeSetting.Equals("auto", StringComparison.OrdinalIgnoreCase))
            semitones = FindBestTranspose(notes, midiToKey);
        else
            semitones = int.Parse(transposeSetting);

        var transposed = new List<NoteInfo>();
        int mapped = 0;

        foreach (var note in notes)
        {
            int shifted = note.MidiNote + semitones;
            shifted = FitToRange(shifted, midiToKey);

            if (midiToKey.ContainsKey(shifted))
            {
                transposed.Add(note with { MidiNote = shifted });
                mapped++;
            }
            else
            {
                // accidental
                if (accidentalPolicy == AccidentalPolicy.Nearest)
                {
                    int nearest = FindNearest(shifted, midiToKey);
                    if (nearest >= 0)
                    {
                        transposed.Add(note with { MidiNote = nearest });
                        mapped++;
                    }
                }
                // Skip: note is dropped
            }
        }

        double coverage = notes.Count > 0 ? (double)mapped / notes.Count * 100 : 100;
        return new TransposeResult { Notes = transposed, Semitones = semitones, CoveragePercent = coverage };
    }

    public static int FindBestTranspose(List<NoteInfo> notes, Dictionary<int, string> midiToKey)
    {
        var options = GetTopTransposeOptions(notes, midiToKey, 1);
        return options.Count > 0 ? options[0].Semitones : 0;
    }

    public static List<TransposeOption> GetTopTransposeOptions(
        List<NoteInfo> notes, Dictionary<int, string> midiToKey, int count = 5)
    {
        if (notes.Count == 0)
            return [new TransposeOption(0, 100.0, 0)];

        var all = new List<TransposeOption>();

        for (int shift = -36; shift <= 36; shift++)
        {
            int mapped = 0;
            foreach (var note in notes)
            {
                int shifted = note.MidiNote + shift;
                shifted = FitToRange(shifted, midiToKey);
                if (midiToKey.ContainsKey(shifted))
                    mapped++;
            }

            double pct = (double)mapped / notes.Count * 100;
            all.Add(new TransposeOption(shift, pct, mapped));
        }

        return all
            .OrderByDescending(o => o.CoveragePercent)
            .ThenBy(o => Math.Abs(o.Semitones))
            .Take(count)
            .ToList();
    }

    private static int FitToRange(int midiNote, Dictionary<int, string> midiToKey)
    {
        if (midiToKey.Count == 0) return midiNote;

        int minKey = midiToKey.Keys.Min();
        int maxKey = midiToKey.Keys.Max();

        while (midiNote < minKey && midiNote + 12 <= 127)
            midiNote += 12;
        while (midiNote > maxKey && midiNote - 12 >= 0)
            midiNote -= 12;

        return midiNote;
    }

    private static int FindNearest(int midiNote, Dictionary<int, string> midiToKey)
    {
        int best = -1;
        int bestDist = int.MaxValue;

        foreach (var key in midiToKey.Keys)
        {
            int dist = Math.Abs(key - midiNote);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = key;
            }
        }

        return best;
    }

    public static Dictionary<int, string> BuildMidiToKeyMap(Dictionary<string, string> noteToKey)
    {
        var map = new Dictionary<int, string>();
        foreach (var (noteName, key) in noteToKey)
        {
            int midi = NoteHelper.NameToMidiNote(noteName);
            map[midi] = key;
        }
        return map;
    }
}
