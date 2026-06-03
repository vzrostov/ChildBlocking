using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Core.Abstractions;

public interface IIdleStateProvider
{
    Task<IdleState> GetCurrentAsync(CancellationToken cancellationToken);
}
