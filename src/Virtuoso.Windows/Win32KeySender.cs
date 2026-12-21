namespace Virtuoso.Windows;

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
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
        if (key.Length == 1 && char.IsAsciiLetterUpper(key[0]))
            return key[0];

        return key switch
        {
            "D0" => 0x30, "D1" => 0x31, "D2" => 0x32, "D3" => 0x33, "D4" => 0x34,
            "D5" => 0x35, "D6" => 0x36, "D7" => 0x37, "D8" => 0x38, "D9" => 0x39,
            "F1" => 0x70, "F2" => 0x71, "F3" => 0x72, "F4" => 0x73, "F5" => 0x74,
            "F6" => 0x75, "F7" => 0x76, "F8" => 0x77, "F9" => 0x78, "F10" => 0x79,
            "F11" => 0x7A, "F12" => 0x7B,
            "Space" or "SPACE" => 0x20, "Enter" or "ENTER" => 0x0D,
            "Tab" or "TAB" => 0x09, "Escape" or "ESCAPE" => 0x1B,
            "Up" or "UP" => 0x26, "Down" or "DOWN" => 0x28,
            "Left" or "LEFT" => 0x25, "Right" or "RIGHT" => 0x27,
            ";" => 0xBA, "=" => 0xBB, "," => 0xBC, "-" => 0xBD,
            "." => 0xBE, "/" => 0xBF, "`" => 0xC0,
            "[" => 0xDB, "\\" => 0xDC, "]" => 0xDD, "'" => 0xDE,
            _ => throw new ArgumentException($"Tecla desconhecida: {key}")
        };
    }
}
