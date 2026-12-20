namespace Virtuoso.Console;

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Virtuoso.Core.Abstractions;
using Virtuoso.Core.Models;

[SupportedOSPlatform("windows")]
public partial class Win32HotkeySource : IHotkeySource
{
    private Thread? _thread;
    private volatile bool _running;
    private readonly Dictionary<int, HotkeyCommand> _bindings;

    public event Action<HotkeyCommand>? Pressed;

    [LibraryImport("user32.dll")]
    private static partial short GetAsyncKeyState(int vKey);

    public Win32HotkeySource(string playPause, string stop, string next)
    {
        _bindings = new()
        {
            [KeyToVk(playPause)] = HotkeyCommand.PlayPause,
            [KeyToVk(stop)] = HotkeyCommand.Stop,
            [KeyToVk(next)] = HotkeyCommand.Next
        };
    }

    public void Start()
    {
        _running = true;
        _thread = new Thread(PollLoop) { IsBackground = true, Name = "Win32Hotkey" };
        _thread.Start();
    }

    public void Stop() => _running = false;

    private void PollLoop()
    {
        var wasDown = new Dictionary<int, bool>();
        foreach (var vk in _bindings.Keys)
            wasDown[vk] = false;

        while (_running)
        {
            foreach (var (vk, cmd) in _bindings)
            {
                bool isDown = (GetAsyncKeyState(vk) & 0x8000) != 0;
                if (!isDown && wasDown[vk])
                    Pressed?.Invoke(cmd);
                wasDown[vk] = isDown;
            }
            Thread.Sleep(15);
        }
    }

    private static int KeyToVk(string key) => key.ToUpperInvariant() switch
    {
        "F1" => 0x70, "F2" => 0x71, "F3" => 0x72, "F4" => 0x73, "F5" => 0x74,
        "F6" => 0x75, "F7" => 0x76, "F8" => 0x77, "F9" => 0x78, "F10" => 0x79,
        "F11" => 0x7A, "F12" => 0x7B,
        _ when key.Length == 1 && char.IsAsciiLetterUpper(key[0]) => key[0],
        _ => throw new ArgumentException($"Hotkey não suportada: {key}")
    };
}
