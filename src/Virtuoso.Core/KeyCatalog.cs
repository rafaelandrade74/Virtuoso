namespace Virtuoso.Core;

public sealed record KeyInfo(
    string Canonical,
    string DisplayLabel,
    string BrowserCode,
    int VirtualKey);

public static class KeyCatalog
{
    private static readonly Dictionary<string, KeyInfo> _byCanonical = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, KeyInfo> _byBrowserCode = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> _aliases = new(StringComparer.OrdinalIgnoreCase);

    static KeyCatalog()
    {
        // Letters A-Z
        for (char c = 'A'; c <= 'Z'; c++)
        {
            var s = c.ToString();
            Register(s, s, $"Key{c}", c);
        }

        // Digits D0-D9 with alias "0"-"9"
        for (int i = 0; i <= 9; i++)
        {
            Register($"D{i}", i.ToString(), $"Digit{i}", 0x30 + i);
            _aliases[i.ToString()] = $"D{i}";
        }

        // Function keys
        for (int i = 1; i <= 12; i++)
            Register($"F{i}", $"F{i}", $"F{i}", 0x6F + i);

        // Punctuation & symbols
        Register(",", ",", "Comma", 0xBC);
        Register(".", ".", "Period", 0xBE);
        Register("/", "/", "Slash", 0xBF);
        Register(";", ";", "Semicolon", 0xBA);
        Register("'", "'", "Quote", 0xDE);
        Register("[", "[", "BracketLeft", 0xDB);
        Register("]", "]", "BracketRight", 0xDD);
        Register("\\", "\\", "Backslash", 0xDC);
        Register("-", "-", "Minus", 0xBD);
        Register("=", "=", "Equal", 0xBB);
        Register("`", "`", "Backquote", 0xC0);

        // Special keys
        Register("Space", "Space", "Space", 0x20);
        Register("Enter", "Enter", "Enter", 0x0D);
        Register("Tab", "Tab", "Tab", 0x09);
        Register("Escape", "Esc", "Escape", 0x1B);
        Register("Up", "↑", "ArrowUp", 0x26);
        Register("Down", "↓", "ArrowDown", 0x28);
        Register("Left", "←", "ArrowLeft", 0x25);
        Register("Right", "→", "ArrowRight", 0x27);
    }

    private static void Register(string canonical, string display, string browserCode, int vk)
    {
        var info = new KeyInfo(canonical, display, browserCode, vk);
        _byCanonical[canonical] = info;
        _byBrowserCode[browserCode] = info;
    }

    public static KeyInfo? Get(string canonicalOrAlias)
    {
        if (_byCanonical.TryGetValue(canonicalOrAlias, out var info))
            return info;
        if (_aliases.TryGetValue(canonicalOrAlias, out var canonical))
            return _byCanonical.GetValueOrDefault(canonical);
        return null;
    }

    public static KeyInfo? FromBrowserCode(string code)
        => _byBrowserCode.GetValueOrDefault(code);

    public static KeyInfo? FromVirtualKey(int vk)
        => _byCanonical.Values.FirstOrDefault(k => k.VirtualKey == vk);

    public static string Normalize(string keyName)
    {
        var info = Get(keyName);
        return info?.Canonical ?? keyName;
    }

    public static bool IsValid(string keyName) => Get(keyName) != null;

    public static IReadOnlyCollection<KeyInfo> All => _byCanonical.Values;
}
