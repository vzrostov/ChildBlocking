namespace ChildBlocking.Shared.Models;

public sealed record SessionState
{
    public bool IsUserLoggedIn { get; init; }
    public bool IsLocked { get; init; }
    public bool IsSleeping { get; init; }

    public static SessionState Active { get; } = new()
    {
        IsUserLoggedIn = true,
        IsLocked = false,
        IsSleeping = false
    };
}
