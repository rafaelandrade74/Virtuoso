namespace Virtuoso.Core;

using Melanchall.DryWetMidi.Core;
using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;

public record TrackInfo(int Index, string Name, string Instrument, int NoteCount, bool IsDrums, bool IsProbableMelody);

public record AnalysisResult
{
    public required string FileName { get; init; }
    public required TimeSpan Duration { get; init; }
    public required int TotalNotes { get; init; }
    public required IReadOnlyList<TrackInfo> Tracks { get; init; }
    public required IReadOnlyList<TransposeOption> TransposeOptions { get; init; }
    public required int AppliedTranspose { get; init; }
    public required double CoveragePercent { get; init; }
}

public static class MidiAnalyzer
{
    public static AnalysisResult Analyze(
        string filePath,
        InstrumentOptions instrument,
        int[] trackFilter,
        string transpose = "auto",
        AccidentalPolicy accidentalPolicy = AccidentalPolicy.Skip,
        int topTransposeCount = 5)
    {
        var midiFile = MidiFile.Read(filePath);
        return Analyze(midiFile, Path.GetFileName(filePath), instrument, trackFilter, transpose, accidentalPolicy, topTransposeCount);
    }

    public static AnalysisResult Analyze(
        MidiFile midiFile,
        string fileName,
        InstrumentOptions instrument,
        int[] trackFilter,
        string transpose = "auto",
        AccidentalPolicy accidentalPolicy = AccidentalPolicy.Skip,
        int topTransposeCount = 5)
    {
        var midiToKey = Transposer.BuildMidiToKeyMap(instrument.Keys);
        var rawTracks = MidiReader.ListTracks(midiFile);
        var notes = MidiReader.ReadNotes(midiFile, trackFilter);

        var melodyIdx = FindProbableMelody(rawTracks);
        var tracks = rawTracks.Select(t =>
            new TrackInfo(t.Index, t.Name, t.Instrument, t.NoteCount, t.IsDrums, t.Index == melodyIdx)
        ).ToList();

        var transposeOptions = Transposer.GetTopTransposeOptions(notes, midiToKey, topTransposeCount);
        var result = Transposer.AutoTranspose(notes, midiToKey, transpose, accidentalPolicy);

        var duration = notes.Count > 0
            ? notes.Max(n => n.Start + n.Duration)
            : TimeSpan.Zero;

        return new AnalysisResult
        {
            FileName = fileName,
            Duration = duration,
            TotalNotes = notes.Count,
            Tracks = tracks,
            TransposeOptions = transposeOptions,
            AppliedTranspose = result.Semitones,
            CoveragePercent = result.CoveragePercent
        };
    }

    private static int FindProbableMelody(List<(int Index, string Name, string Instrument, int NoteCount, bool IsDrums)> tracks)
    {
        var candidates = tracks
            .Where(t => !t.IsDrums && t.NoteCount > 0)
            .ToList();

        if (candidates.Count == 0) return -1;

        var melodyHints = new[] { "melody", "melodia", "voice", "voz", "lead", "vocal", "piano", "guitar", "violino", "violin", "flute", "flauta" };
        var hinted = candidates.FirstOrDefault(t =>
            melodyHints.Any(h => t.Name.Contains(h, StringComparison.OrdinalIgnoreCase)));
        if (hinted != default) return hinted.Index;

        return candidates.OrderByDescending(t => t.NoteCount).First().Index;
    }
}
