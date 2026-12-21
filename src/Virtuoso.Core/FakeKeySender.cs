namespace Virtuoso.Core;

using System.Collections.Concurrent;
using System.Diagnostics;
using Virtuoso.Core.Abstractions;

public class FakeKeySender : IKeySender
{
    private readonly Stopwatch _sw = Stopwatch.StartNew();
    private readonly HashSet<string> _pressed = new();
    private readonly ConcurrentBag<(TimeSpan Time, string Key, bool Down, int Midi)> _log = new();

    public Action<string, bool, int>? OnKeyEvent { get; set; }

    public IReadOnlyCollection<(TimeSpan Time, string Key, bool Down, int Midi)> EventLog => _log.ToArray();

    public void Down(string key, int midiNote = -1)
    {
        _pressed.Add(key);
        _log.Add((_sw.Elapsed, key, true, midiNote));
        OnKeyEvent?.Invoke(key, true, midiNote);
    }

    public void Up(string key, int midiNote = -1)
    {
        _pressed.Remove(key);
        _log.Add((_sw.Elapsed, key, false, midiNote));
        OnKeyEvent?.Invoke(key, false, midiNote);
    }

    public void ReleaseAll()
    {
        foreach (var key in _pressed.ToList())
            Up(key);
        _pressed.Clear();
    }
}
