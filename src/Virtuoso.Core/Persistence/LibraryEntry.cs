namespace Virtuoso.Core.Persistence;

using Virtuoso.Core.Models;

public class LibraryEntry
{
    public required string FilePath { get; set; }
    public string? DisplayName { get; set; }
    public TrackOptions? Options { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastPlayedAt { get; set; }
}
