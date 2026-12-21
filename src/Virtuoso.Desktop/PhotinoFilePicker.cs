using Photino.NET;
using Virtuoso.Core.Abstractions;

namespace Virtuoso.Desktop;

public class PhotinoFilePicker : IFilePicker
{
    private readonly PhotinoWindow _window;

    public PhotinoFilePicker(PhotinoWindow window)
    {
        _window = window;
    }

    public async Task<string[]> PickMidiFilesAsync()
    {
        var result = await _window.ShowOpenFileAsync("*.mid;*.midi", "Selecionar arquivos MIDI");
        return result ?? [];
    }
}
