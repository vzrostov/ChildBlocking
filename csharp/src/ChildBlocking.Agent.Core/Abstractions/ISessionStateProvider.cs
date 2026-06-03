using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Core.Abstractions;

public interface ISessionStateProvider
{
    Task<SessionState> GetCurrentAsync(CancellationToken cancellationToken);
}
