namespace Virtuoso.Core;

using System.Text.RegularExpressions;

public static partial class NoteHelper
{
    private static readonly string[] NoteNames = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"];

    public static string MidiNoteToName(int midiNote)
    {
        int octave = midiNote / 12 - 1;
        int noteIndex = midiNote % 12;
        return $"{NoteNames[noteIndex]}{octave}";
    }

    public static int NameToMidiNote(string name)
    {
        var match = NoteRegex().Match(name);
        if (!match.Success)
            throw new ArgumentException($"Invalid note name: '{name}'");

        string notePart = match.Groups[1].Value;
        int octave = int.Parse(match.Groups[2].Value);

        int noteIndex = Array.IndexOf(NoteNames, notePart);
        if (noteIndex < 0)
            throw new ArgumentException($"Invalid note: '{notePart}'");

        return (octave + 1) * 12 + noteIndex;
    }

    public static bool IsValidNoteName(string name) => NoteRegex().IsMatch(name);

    public static bool IsAccidental(int midiNote)
    {
        int noteIndex = midiNote % 12;
        return noteIndex is 1 or 3 or 6 or 8 or 10;
    }

    [GeneratedRegex(@"^([A-G]#?)(-?\d+)$")]
    private static partial Regex NoteRegex();
}
