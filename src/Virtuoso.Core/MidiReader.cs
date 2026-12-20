namespace Virtuoso.Core;

using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Virtuoso.Core.Models;

public static class MidiReader
{
    public static List<NoteInfo> ReadNotes(MidiFile midiFile, int[] trackFilter)
    {
        var tempoMap = midiFile.GetTempoMap();
        var chunks = midiFile.GetTrackChunks().ToList();
        var result = new List<NoteInfo>();

        HashSet<int>? allowedTracks = trackFilter.Length > 0 ? new(trackFilter) : null;

        for (int i = 0; i < chunks.Count; i++)
        {
            if (allowedTracks != null && !allowedTracks.Contains(i))
                continue;

            foreach (var note in chunks[i].GetNotes())
            {
                if (note.Channel == 9) // channel 10 (0-indexed = 9) is percussion
                    continue;

                var startTime = note.TimeAs<MetricTimeSpan>(tempoMap);
                var endTime = note.EndTimeAs<MetricTimeSpan>(tempoMap);

                var start = MetricToTimeSpan(startTime);
                var end = MetricToTimeSpan(endTime);

                result.Add(new NoteInfo(note.NoteNumber, start, end - start));
            }
        }

        return result.OrderBy(n => n.Start).ThenBy(n => n.MidiNote).ToList();
    }

    public static List<(int Index, string Name, string Instrument, int NoteCount)> ListTracks(MidiFile midiFile)
    {
        var chunks = midiFile.GetTrackChunks().ToList();
        var result = new List<(int, string, string, int)>();

        for (int i = 0; i < chunks.Count; i++)
        {
            var chunk = chunks[i];
            var name = chunk.Events.OfType<SequenceTrackNameEvent>().FirstOrDefault()?.Text ?? "(sem nome)";
            var program = chunk.Events.OfType<ProgramChangeEvent>().FirstOrDefault();
            string instrument = program != null
                ? $"Program {program.ProgramNumber}"
                : "(padrão)";
            int noteCount = chunk.GetNotes().Count();
            result.Add((i, name, instrument, noteCount));
        }

        return result;
    }

    private static TimeSpan MetricToTimeSpan(MetricTimeSpan m) =>
        TimeSpan.FromTicks(m.TotalMicroseconds * 10);
}
