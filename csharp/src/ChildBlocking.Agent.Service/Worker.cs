using ChildBlocking.Agent.Core.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ChildBlocking.Agent.Service;

public sealed class Worker : BackgroundService
{
    private readonly AgentEngine _engine;
    private readonly ILogger<Worker> _logger;

    public Worker(AgentEngine engine, ILogger<Worker> logger)
    {
        _engine = engine;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ChildBlocking Agent started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var status = await _engine.TickAsync(stoppingToken);
                _logger.LogInformation(
                    "Remaining: {RemainingSeconds}s, Used: {UsedTodaySeconds}s, State: {State}",
                    status.RemainingSeconds,
                    status.UsedTodaySeconds,
                    status.State);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // normal shutdown
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Agent tick failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }
}
