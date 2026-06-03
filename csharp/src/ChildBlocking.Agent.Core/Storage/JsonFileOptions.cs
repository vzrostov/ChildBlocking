namespace ChildBlocking.Agent.Core.Storage;

public sealed record JsonFileOptions
{
    public string DataDirectory { get; init; } = Path.Combine(AppContext.BaseDirectory, "data");

    public string ConfigPath => Path.Combine(DataDirectory, "config.json");
    public string UsagePath => Path.Combine(DataDirectory, "usage.json");
    public string EventsPath => Path.Combine(DataDirectory, "events.log");
}
