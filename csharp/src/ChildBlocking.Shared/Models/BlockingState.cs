namespace ChildBlocking.Shared.Models;

public enum BlockingState
{
    Idle = 0,
    Active = 1,
    Warning = 2,
    LimitExceeded = 3,
    Locked = 4,
    ManualLocked = 5
}
