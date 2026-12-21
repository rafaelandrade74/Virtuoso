namespace Virtuoso.Core.Persistence;

public interface ILibraryStore
{
    IReadOnlyList<LibraryEntry> Entries { get; }
    void Add(LibraryEntry entry);
    void Update(LibraryEntry entry);
    void Remove(string filePath);
    LibraryEntry? GetByPath(string filePath);
    void Reload();
}
