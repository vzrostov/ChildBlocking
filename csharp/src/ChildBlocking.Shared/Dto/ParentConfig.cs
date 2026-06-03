namespace ChildBlocking.Shared.Dto;

public sealed record ParentConfig
{
    public int SchemaVersion { get; init; } = 1;
    public List<ChildDeviceConfig> Children { get; init; } = [];
}
