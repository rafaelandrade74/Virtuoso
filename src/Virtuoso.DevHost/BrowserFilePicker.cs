using Virtuoso.Core.Abstractions;

namespace Virtuoso.DevHost;

public class BrowserFilePicker : IFilePicker
{
    public Task<string[]> PickMidiFilesAsync()
    {
        return Task.FromResult(Array.Empty<string>());
    }
}
