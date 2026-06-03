namespace ChildBlocking.Shared.Models;

public sealed record AgentStatus
{
    public int DailyLimitSeconds { get; init; }
    public int UsedTodaySeconds { get; init; }
    public int ExtraTimeSeconds { get; init; }
    public int RemainingSeconds { get; init; }
    public bool IsLocked { get; init; }
    public bool IsIdle { get; init; }
    public bool IsUserLoggedIn { get; init; }
    public BlockingState State { get; init; } = BlockingState.Idle;
}
