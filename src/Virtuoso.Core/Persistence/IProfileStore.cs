namespace Virtuoso.Core.Persistence;

using Virtuoso.Core.Configuration;

public interface IProfileStore
{
    IReadOnlyList<InstrumentOptions> Instruments { get; }
    InstrumentOptions? GetByName(string name);
    void Add(InstrumentOptions instrument);
    void Update(InstrumentOptions instrument);
    void Remove(string name);
    void Reload();
}
