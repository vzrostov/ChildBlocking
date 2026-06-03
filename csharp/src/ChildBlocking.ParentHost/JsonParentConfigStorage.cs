using System.Text.Json;
using ChildBlocking.Shared.Dto;

namespace ChildBlocking.ParentHost;

public sealed class JsonParentConfigStorage : IParentConfigStorage
{
    private readonly string _path;
    private readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public JsonParentConfigStorage(string path)
    {
        _path = path;
    }

    public async Task<ParentConfig> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_path))
        {
            var config = new ParentConfig();
            await SaveAsync(config, cancellationToken);
            return config;
        }

        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<ParentConfig>(stream, _options, cancellationToken)
            ?? new ParentConfig();
    }

    public async Task SaveAsync(ParentConfig config, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temp = _path + ".tmp";
        await using (var stream = File.Create(temp))
        {
            await JsonSerializer.SerializeAsync(stream, config, _options, cancellationToken);
        }

        File.Move(temp, _path, overwrite: true);
    }
}
