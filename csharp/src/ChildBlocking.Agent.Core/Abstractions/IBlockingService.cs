namespace ChildBlocking.Agent.Core.Abstractions;

public interface IBlockingService
{
    Task LockAsync(CancellationToken cancellationToken);
}
