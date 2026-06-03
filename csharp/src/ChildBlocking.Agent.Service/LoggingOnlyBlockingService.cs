using ChildBlocking.Agent.Core.Abstractions;

namespace ChildBlocking.Agent.Service;

public sealed class LoggingOnlyBlockingService : IBlockingService
{
    private readonly ILogger<LoggingOnlyBlockingService> _logger;

    public LoggingOnlyBlockingService(ILogger<LoggingOnlyBlockingService> logger)
    {
        _logger = logger;
    }

    public Task LockAsync(CancellationToken cancellationToken)
    {
        _logger.LogWarning("Blocking requested, but real blocking is disabled by configuration.");
        return Task.CompletedTask;
    }
}
