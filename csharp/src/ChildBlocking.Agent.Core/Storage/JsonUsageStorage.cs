using System.Text.Json;
using ChildBlocking.Agent.Core.Abstractions;
using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Core.Storage;

public sealed class JsonUsageStorage : IUsageStorage
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly JsonFileOptions _options;

    public JsonUsageStorage(JsonFileOptions options)
    {
        _options = options;
    }

    public async Task<UsageState> LoadAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_options.DataDirectory);

        if (!File.Exists(_options.UsagePath))
        {
            var defaultState = new UsageState();
            await SaveAsync(defaultState, cancellationToken);
            return defaultState;
        }

        await using var stream = File.OpenRead(_options.UsagePath);
        var usage = await JsonSerializer.DeserializeAsync<UsageState>(stream, SerializerOptions, cancellationToken);
        return usage ?? new UsageState();
    }

    public async Task SaveAsync(UsageState state, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_options.DataDirectory);
        await using var stream = File.Create(_options.UsagePath);
        await JsonSerializer.SerializeAsync(stream, state, SerializerOptions, cancellationToken);
    }
}
