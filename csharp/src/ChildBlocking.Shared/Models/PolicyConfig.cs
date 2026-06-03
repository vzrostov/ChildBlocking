namespace ChildBlocking.Shared.Models;

public sealed record PolicyConfig
{
    public int SchemaVersion { get; init; } = 1;
    public int DailyLimitSeconds { get; init; } = 2 * 60 * 60;
    public int IdleTimeoutSeconds { get; init; } = 5 * 60;
    public int WarningGraceSeconds { get; init; } = 10;
}
