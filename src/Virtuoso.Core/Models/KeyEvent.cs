namespace Virtuoso.Core.Models;

public record KeyEvent(TimeSpan At, string Key, bool Down, int MidiNote);
