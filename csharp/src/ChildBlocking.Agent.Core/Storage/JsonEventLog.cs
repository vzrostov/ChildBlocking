using System.Text.Json;
using System.Linq;
using ChildBlocking.Agent.Core.Abstractions;
using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Core.Storage;

public sealed class JsonEventLog : IEventLog
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly JsonFileOptions _options;

    public JsonEventLog(JsonFileOptions options)
    {
        _options = options;
    }

    public async Task AppendAsync(EventLogItem item, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_options.DataDirectory);
        var json = JsonSerializer.Serialize(item, SerializerOptions);
        await File.AppendAllTextAsync(_options.EventsPath, json + Environment.NewLine, cancellationToken);
    }

    public async Task<IReadOnlyList<EventLogItem>> ReadLatestAsync(int count, CancellationToken cancellationToken)
    {
        if (!File.Exists(_options.EventsPath))
        {
            return [];
        }

        var lines = await File.ReadAllLinesAsync(_options.EventsPath, cancellationToken);

        return System.Linq.Enumerable.Reverse(lines)
            .Take(count)
            .Select(TryDeserialize)
            .Where(item => item is not null)
            .Cast<EventLogItem>()
            .Reverse()
            .ToArray();
    }

    private static EventLogItem? TryDeserialize(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<EventLogItem>(line, SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
