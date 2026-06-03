using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Core.Abstractions;

public interface IUsageStorage
{
    Task<UsageState> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(UsageState state, CancellationToken cancellationToken);
}
