namespace Virtuoso.Core.Tests;

using Xunit;
using Virtuoso.Core.Configuration;

public class MidiAnalyzerTests : IDisposable
{
    private readonly string _samplePath;
    private readonly InstrumentOptions _instrument;

    public MidiAnalyzerTests()
    {
        _instrument = new InstrumentOptions
        {
            Name = "Test",
            Keys = new Dictionary<string, string>
            {
                ["C4"] = "A", ["D4"] = "S", ["E4"] = "D", ["F4"] = "F",
                ["G4"] = "G", ["A4"] = "H", ["B4"] = "J", ["C5"] = "K"
            }
        };

        _samplePath = Path.Combine(Path.GetTempPath(), "virtuoso-test-analyzer.mid");
        var midi = SampleGenerator.GenerateBrilhaBrilha();
        midi.Write(_samplePath, overwriteFile: true);
    }

    public void Dispose()
    {
        if (File.Exists(_samplePath)) File.Delete(_samplePath);
    }

    [Fact]
    public void Analyze_ReturnsValidResult()
    {
        var result = MidiAnalyzer.Analyze(_samplePath, _instrument, []);

        Assert.NotNull(result);
        Assert.Equal(Path.GetFileName(_samplePath), result.FileName);
        Assert.True(result.TotalNotes > 0);
        Assert.True(result.Duration > TimeSpan.Zero);
        Assert.NotEmpty(result.Tracks);
    }

    [Fact]
    public void Analyze_FindsTransposeOptions()
    {
        var result = MidiAnalyzer.Analyze(_samplePath, _instrument, []);
        Assert.NotEmpty(result.TransposeOptions);
        Assert.True(result.CoveragePercent > 0);
    }
}
