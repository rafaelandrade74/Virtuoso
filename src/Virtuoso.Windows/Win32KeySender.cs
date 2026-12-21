namespace Virtuoso.Windows;

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Virtuoso.Core;
using Virtuoso.Core.Abstractions;

[SupportedOSPlatform("windows")]
public partial class Win32KeySender : IKeySender
{
    private readonly HashSet<string> _pressed = new();

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_SCANCODE = 0x0008;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint MAPVK_VK_TO_VSC = 0;

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [LibraryImport("user32.dll")]
    private static partial uint MapVirtualKeyW(uint uCode, uint uMapType);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public INPUTUNION u;
    }

    [StructLayout(LayoutKind.Explicit, Size = 32)]
    private struct INPUTUNION
    {
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public nint dwExtraInfo;
    }

    public void Down(string key, int midiNote = -1)
    {
        _pressed.Add(key);
        SendScanCode(key, false);
    }

    public void Up(string key, int midiNote = -1)
    {
        _pressed.Remove(key);
        SendScanCode(key, true);
    }

    public void ReleaseAll()
    {
        foreach (var key in _pressed.ToList())
            Up(key);
        _pressed.Clear();
    }

    public void SendChord(string[] keys)
    {
        var inputs = new INPUT[keys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            uint vk = KeyToVk(keys[i]);
            uint sc = MapVirtualKeyW(vk, MAPVK_VK_TO_VSC);
            inputs[i] = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new INPUTUNION
                {
                    ki = new KEYBDINPUT { wScan = (ushort)sc, dwFlags = KEYEVENTF_SCANCODE }
                }
            };
            _pressed.Add(keys[i]);
        }

        uint sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        if (sent == 0)
        {
            int err = Marshal.GetLastWin32Error();
            System.Console.Error.WriteLine(
                $"[Win32] SendInput retornou 0 (erro {err}). " +
                "Dica: rode como administrador se o jogo estiver como admin.");
        }
    }

    private void SendScanCode(string key, bool up)
    {
        uint vk = KeyToVk(key);
        uint sc = MapVirtualKeyW(vk, MAPVK_VK_TO_VSC);
        uint flags = KEYEVENTF_SCANCODE | (up ? KEYEVENTF_KEYUP : 0);

        var input = new INPUT
        {
            type = INPUT_KEYBOARD,
            u = new INPUTUNION
            {
                ki = new KEYBDINPUT { wScan = (ushort)sc, dwFlags = flags }
            }
        };

        uint sent = SendInput(1, [input], Marshal.SizeOf<INPUT>());
        if (sent == 0)
        {
            int err = Marshal.GetLastWin32Error();
            System.Console.Error.WriteLine(
                $"[Win32] SendInput retornou 0 (erro {err}). " +
                "Dica: rode como administrador se o jogo estiver como admin.");
        }
    }

    private static uint KeyToVk(string key)
    {
        var entry = KeyCatalog.Get(key);
        if (entry != null)
            return (uint)entry.VirtualKey;
        throw new ArgumentException($"Tecla desconhecida: {key}");
    }
}
