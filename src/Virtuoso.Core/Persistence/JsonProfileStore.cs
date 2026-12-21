namespace Virtuoso.Core.Persistence;

using Virtuoso.Core.Configuration;

public class ProfileData
{
    public List<InstrumentOptions> Instruments { get; set; } = [];
}

public class JsonProfileStore : JsonFileStore<ProfileData>, IProfileStore
{
    public JsonProfileStore() : base(DefaultAppDataPath("profiles.json")) { }
    public JsonProfileStore(string path) : base(path) { }

    public IReadOnlyList<InstrumentOptions> Instruments => Data.Instruments;

    public InstrumentOptions? GetByName(string name) =>
        Data.Instruments.FirstOrDefault(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public void Add(InstrumentOptions instrument)
    {
        Data.Instruments.Add(instrument);
        Persist();
    }

    public void Update(InstrumentOptions instrument)
    {
        var idx = Data.Instruments.FindIndex(i => i.Name.Equals(instrument.Name, StringComparison.OrdinalIgnoreCase));
        if (idx >= 0)
            Data.Instruments[idx] = instrument;
        else
            Data.Instruments.Add(instrument);
        Persist();
    }

    public void Remove(string name)
    {
        Data.Instruments.RemoveAll(i => i.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        Persist();
    }
}
