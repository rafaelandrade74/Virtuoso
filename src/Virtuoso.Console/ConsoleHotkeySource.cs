namespace Virtuoso.Console;

using Virtuoso.Core.Abstractions;
using Virtuoso.Core.Models;

public class ConsoleHotkeySource : IHotkeySource
{
    private Thread? _thread;
    private volatile bool _running;
    private readonly Dictionary<ConsoleKey, HotkeyCommand> _bindings;

    public event Action<HotkeyCommand>? Pressed;

    public ConsoleHotkeySource(string playPause, string stop, string next)
    {
        _bindings = new()
        {
            [ParseKey(playPause)] = HotkeyCommand.PlayPause,
            [ParseKey(stop)] = HotkeyCommand.Stop,
            [ParseKey(next)] = HotkeyCommand.Next
        };
    }

    public void Start()
    {
        _running = true;
        _thread = new Thread(ReadLoop) { IsBackground = true, Name = "HotkeyReader" };
        _thread.Start();
    }

    public void Stop() => _running = false;

    private void ReadLoop()
    {
        while (_running)
        {
            if (!System.Console.KeyAvailable)
            {
                Thread.Sleep(50);
                continue;
            }
            var info = System.Console.ReadKey(intercept: true);
            if (_bindings.TryGetValue(info.Key, out var cmd))
                Pressed?.Invoke(cmd);
        }
    }

    private static ConsoleKey ParseKey(string key) =>
        Enum.Parse<ConsoleKey>(key, ignoreCase: true);
}
