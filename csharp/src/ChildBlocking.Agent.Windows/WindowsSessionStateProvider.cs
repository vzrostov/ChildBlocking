using ChildBlocking.Agent.Core.Abstractions;
using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Windows;

public sealed class WindowsSessionStateProvider : ISessionStateProvider
{
    public Task<SessionState> GetCurrentAsync(CancellationToken cancellationToken)
    {
        // Stage 1 implementation is intentionally simple.
        // Proper lock/session/sleep detection should be added in a later stage.
        return Task.FromResult(SessionState.Active);
    }
}
