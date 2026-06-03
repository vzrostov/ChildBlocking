namespace ChildBlocking.Shared.Models;

public sealed record EventLogItem
{
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
    public string Level { get; init; } = "Info";
    public string EventType { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public Dictionary<string, object?> Data { get; init; } = new();
}
