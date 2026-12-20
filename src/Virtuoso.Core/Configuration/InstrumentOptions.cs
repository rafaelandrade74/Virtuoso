namespace Virtuoso.Core.Configuration;

public class InstrumentOptions
{
    public const string SectionName = "Instrument";

    public string Name { get; set; } = "Piano";
    public Dictionary<string, string> Keys { get; set; } = new();
}
