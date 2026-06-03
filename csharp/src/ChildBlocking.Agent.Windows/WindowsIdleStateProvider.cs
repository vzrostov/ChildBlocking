using System.Runtime.InteropServices;
using ChildBlocking.Agent.Core.Abstractions;
using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Windows;

public sealed class WindowsIdleStateProvider : IIdleStateProvider
{
    private readonly TimeSpan _idleTimeout;

    public WindowsIdleStateProvider(TimeSpan idleTimeout)
    {
        _idleTimeout = idleTimeout;
    }

    public Task<IdleState> GetCurrentAsync(CancellationToken cancellationToken)
    {
        var idleTime = GetIdleTime();
        return Task.FromResult(new IdleState
        {
            IdleTime = idleTime,
            IsIdle = idleTime >= _idleTimeout
        });
    }

    private static TimeSpan GetIdleTime()
    {
        var info = new LASTINPUTINFO
        {
            cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>()
        };

        if (!GetLastInputInfo(ref info))
        {
            return TimeSpan.Zero;
        }

        var tickCount = Environment.TickCount64;
        var lastInputTick = info.dwTime;
        var idleMilliseconds = Math.Max(0, tickCount - lastInputTick);
        return TimeSpan.FromMilliseconds(idleMilliseconds);
    }

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

    [StructLayout(LayoutKind.Sequential)]
    private struct LASTINPUTINFO
    {
        public uint cbSize;
        public uint dwTime;
    }
}
