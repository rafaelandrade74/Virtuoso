namespace Virtuoso.Core.Persistence;

public class LibraryData
{
    public List<LibraryEntry> Entries { get; set; } = [];
}

public class JsonLibraryStore : JsonFileStore<LibraryData>, ILibraryStore
{
    public JsonLibraryStore() : base(DefaultAppDataPath("library.json")) { }
    public JsonLibraryStore(string path) : base(path) { }

    public IReadOnlyList<LibraryEntry> Entries => Data.Entries;

    public LibraryEntry? GetByPath(string filePath) =>
        Data.Entries.FirstOrDefault(e => e.FilePath.Equals(filePath, StringComparison.OrdinalIgnoreCase));

    public void Add(LibraryEntry entry)
    {
        Data.Entries.Add(entry);
        Persist();
    }

    public void Update(LibraryEntry entry)
    {
        var idx = Data.Entries.FindIndex(e => e.FilePath.Equals(entry.FilePath, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
            Data.Entries[idx] = entry;
        else
            Data.Entries.Add(entry);
        Persist();
    }

    public void Remove(string filePath)
    {
        Data.Entries.RemoveAll(e => e.FilePath.Equals(filePath, StringComparison.OrdinalIgnoreCase));
        Persist();
    }
}
