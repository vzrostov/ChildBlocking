using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Core.Abstractions;

public interface IPolicyStorage
{
    Task<PolicyConfig> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(PolicyConfig config, CancellationToken cancellationToken);
}
