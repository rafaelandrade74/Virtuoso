namespace Virtuoso.Console;

using System.Diagnostics;
using Virtuoso.Core;
using Virtuoso.Core.Abstractions;

public class FakeKeySender : IKeySender
{
    private readonly Stopwatch _sw = Stopwatch.StartNew();
    private readonly HashSet<string> _pressed = new();

    public void Down(string key, int midiNote = -1)
    {
        _pressed.Add(key);
        var note = midiNote >= 0 ? $" ({NoteHelper.MidiNoteToName(midiNote)})" : "";
        System.Console.WriteLine($"[{_sw.Elapsed:mm\\:ss\\.fff}] DOWN {key}{note}");
    }

    public void Up(string key, int midiNote = -1)
    {
        _pressed.Remove(key);
        var note = midiNote >= 0 ? $" ({NoteHelper.MidiNoteToName(midiNote)})" : "";
        System.Console.WriteLine($"[{_sw.Elapsed:mm\\:ss\\.fff}] UP   {key}{note}");
    }

    public void ReleaseAll()
    {
        foreach (var key in _pressed.ToList())
            Up(key);
        _pressed.Clear();
    }
}
