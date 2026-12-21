namespace Virtuoso.Core.Abstractions;

public interface IFilePicker
{
    Task<string[]> PickMidiFilesAsync();
}
