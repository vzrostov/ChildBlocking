using System.Runtime.InteropServices;
using ChildBlocking.Agent.Core.Abstractions;

namespace ChildBlocking.Agent.Windows;

public sealed class WindowsBlockingService : IBlockingService
{
    public Task LockAsync(CancellationToken cancellationToken)
    {
        LockWorkStation();
        return Task.CompletedTask;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool LockWorkStation();
}
