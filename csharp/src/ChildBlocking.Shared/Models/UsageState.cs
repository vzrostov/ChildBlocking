namespace ChildBlocking.Shared.Models;

public sealed record UsageState
{
    public int SchemaVersion { get; init; } = 1;
    public DateOnly Date { get; init; } = DateOnly.FromDateTime(DateTime.Now);
    public int UsedTodaySeconds { get; init; }
    public int ExtraTimeSeconds { get; init; }
    public bool IsManualLocked { get; init; }
    public string[] WarningsShown { get; init; } = [];
}
