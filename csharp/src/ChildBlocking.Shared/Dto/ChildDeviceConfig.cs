namespace ChildBlocking.Shared.Dto;

public sealed record ChildDeviceConfig
{
    public string Id { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string Host { get; init; } = "";
    public int Port { get; init; } = 5055;
}
