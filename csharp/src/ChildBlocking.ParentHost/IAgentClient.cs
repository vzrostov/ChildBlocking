using ChildBlocking.Shared.Dto;
using ChildBlocking.Shared.Models;

namespace ChildBlocking.ParentHost;

public interface IAgentClient
{
    Task<AgentStatusDto> GetStatusAsync(ChildDeviceConfig child, CancellationToken ct);
    Task<PolicyConfig> GetConfigAsync(ChildDeviceConfig child, CancellationToken ct);
    Task SetConfigAsync(ChildDeviceConfig child, PolicyConfig config, CancellationToken ct);
    Task ExtendAsync(ChildDeviceConfig child, ExtendTimeRequest request, CancellationToken ct);
    Task LockAsync(ChildDeviceConfig child, CancellationToken ct);
    Task UnlockAsync(ChildDeviceConfig child, CancellationToken ct);
    Task<IReadOnlyList<EventLogItem>> GetEventsAsync(ChildDeviceConfig child, CancellationToken ct);
}
