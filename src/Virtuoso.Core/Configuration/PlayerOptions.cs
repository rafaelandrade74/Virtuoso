namespace Virtuoso.Core.Configuration;

public enum PlayMode
{
    Tap,
    Sustain
}

public enum AccidentalPolicy
{
    Skip,
    Nearest
}

public class PlayerOptions
{
    public const string SectionName = "Player";

    public PlayMode Mode { get; set; } = PlayMode.Tap;
    public int TapDurationMs { get; set; } = 30;
    public double Speed { get; set; } = 1.0;
    public string Transpose { get; set; } = "auto";
    public AccidentalPolicy AccidentalPolicy { get; set; } = AccidentalPolicy.Nearest;
    public int ChordWindowMs { get; set; } = 15;
    public int StartDelaySeconds { get; set; } = 3;
    public int[] Tracks { get; set; } = [];
    public bool DryRun { get; set; }
}
