namespace ChildBlocking.Shared.Dto;

public sealed record ExtendTimeRequest
{
    public int ExtraSeconds { get; init; }
    public string? Reason { get; init; }
}
