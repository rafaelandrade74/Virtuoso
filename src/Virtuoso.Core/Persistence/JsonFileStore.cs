namespace Virtuoso.Core.Persistence;

using System.Text.Json;
using System.Text.Json.Serialization;

public abstract class JsonFileStore<T> where T : new()
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    protected readonly string FilePath;
    protected T Data;
    private readonly object _lock = new();

    protected JsonFileStore(string filePath)
    {
        FilePath = filePath;
        Data = Load();
    }

    private T Load()
    {
        if (!File.Exists(FilePath))
            return new T();
        var json = File.ReadAllText(FilePath);
        return JsonSerializer.Deserialize<T>(json, JsonOpts) ?? new T();
    }

    protected void Persist()
    {
        lock (_lock)
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(Data, JsonOpts);
            File.WriteAllText(FilePath, json);
        }
    }

    public void Reload() => Data = Load();

    public static string DefaultAppDataPath(string fileName)
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Virtuoso");
        return Path.Combine(folder, fileName);
    }
}
