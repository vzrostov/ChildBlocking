using ChildBlocking.Agent.Core.Abstractions;

namespace ChildBlocking.Agent.Core.Services;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    public DateOnly LocalDate => DateOnly.FromDateTime(DateTime.Now);
}
