namespace ChildBlocking.Shared.Dto;

public sealed record AgentStatusDto
{
    public int DailyLimitSeconds { get; init; }
    public int UsedTodaySeconds { get; init; }
    public int ExtraTimeSeconds { get; init; }
    public int RemainingSeconds { get; init; }
    public bool IsLocked { get; init; }
    public bool IsIdle { get; init; }
    public bool IsUserLoggedIn { get; init; }
    public string State { get; init; } = "Unknown";
}
