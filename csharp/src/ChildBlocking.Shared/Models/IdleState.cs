namespace ChildBlocking.Shared.Models;

public sealed record IdleState
{
    public bool IsIdle { get; init; }
    public TimeSpan IdleTime { get; init; }

    public static IdleState Active { get; } = new()
    {
        IsIdle = false,
        IdleTime = TimeSpan.Zero
    };
}
