namespace ChildBlocking.Shared.Dto;

public sealed record DiscoveryRequest
{
    public string Type { get; init; } = "ChildBlocking.DiscoveryRequest";
    public int ProtocolVersion { get; init; } = 1;
}

public sealed record DiscoveryResponse
{
    public string Type { get; init; } = "ChildBlocking.DiscoveryResponse";
    public int ProtocolVersion { get; init; } = 1;
    public string DeviceName { get; init; } = Environment.MachineName;
    public string Host { get; init; } = "";
    public int Port { get; init; } = 5055;
    public string AgentVersion { get; init; } = "0.2.0";
}
