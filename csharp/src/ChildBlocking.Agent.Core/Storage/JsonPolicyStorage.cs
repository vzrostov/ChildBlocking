using System.Text.Json;
using ChildBlocking.Agent.Core.Abstractions;
using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Core.Storage;

public sealed class JsonPolicyStorage : IPolicyStorage
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly JsonFileOptions _options;

    public JsonPolicyStorage(JsonFileOptions options)
    {
        _options = options;
    }

    public async Task<PolicyConfig> LoadAsync(CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_options.DataDirectory);

        if (!File.Exists(_options.ConfigPath))
        {
            var defaultConfig = new PolicyConfig();
            await SaveAsync(defaultConfig, cancellationToken);
            return defaultConfig;
        }

        await using var stream = File.OpenRead(_options.ConfigPath);
        var config = await JsonSerializer.DeserializeAsync<PolicyConfig>(stream, SerializerOptions, cancellationToken);
        return config ?? new PolicyConfig();
    }

    public async Task SaveAsync(PolicyConfig config, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_options.DataDirectory);
        await using var stream = File.Create(_options.ConfigPath);
        await JsonSerializer.SerializeAsync(stream, config, SerializerOptions, cancellationToken);
    }
}
