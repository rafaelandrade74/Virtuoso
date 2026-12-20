namespace Virtuoso.Core.Configuration;

public class HotkeyOptions
{
    public const string SectionName = "Hotkeys";

    public string PlayPause { get; set; } = "F9";
    public string Stop { get; set; } = "F8";
    public string Next { get; set; } = "F10";
}
