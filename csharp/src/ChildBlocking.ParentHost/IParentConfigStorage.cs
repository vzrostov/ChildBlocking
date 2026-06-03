using ChildBlocking.Shared.Dto;

namespace ChildBlocking.ParentHost;

public interface IParentConfigStorage
{
    Task<ParentConfig> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(ParentConfig config, CancellationToken cancellationToken);
}
