namespace Virtuoso.Core.Models;

using Virtuoso.Core.Configuration;

public class TrackOptions
{
    public int[] Tracks { get; set; } = [];
    public string Transpose { get; set; } = "auto";
    public double Speed { get; set; } = 1.0;
    public PlayMode Mode { get; set; } = PlayMode.Tap;
    public AccidentalPolicy AccidentalPolicy { get; set; } = AccidentalPolicy.Skip;

    public static TrackOptions FromPlayerOptions(PlayerOptions opts) => new()
    {
        Tracks = opts.Tracks,
        Transpose = opts.Transpose,
        Speed = opts.Speed,
        Mode = opts.Mode,
        AccidentalPolicy = opts.AccidentalPolicy
    };
}
