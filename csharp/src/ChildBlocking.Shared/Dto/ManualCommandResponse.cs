namespace ChildBlocking.Shared.Dto;

public sealed record ManualCommandResponse
{
    public bool Success { get; init; }
    public string? Message { get; init; }
}
