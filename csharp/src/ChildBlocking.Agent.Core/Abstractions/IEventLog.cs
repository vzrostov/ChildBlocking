using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Core.Abstractions;

public interface IEventLog
{
    Task AppendAsync(EventLogItem item, CancellationToken cancellationToken);
    Task<IReadOnlyList<EventLogItem>> ReadLatestAsync(int count, CancellationToken cancellationToken);
}
