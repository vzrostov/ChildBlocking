namespace ChildBlocking.Agent.Core.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
    DateOnly LocalDate { get; }
}
