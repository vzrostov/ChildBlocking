using ChildBlocking.Agent.Core.Abstractions;
using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Core.Services;

public sealed class AgentEngine
{
    private readonly IPolicyStorage _policyStorage;
    private readonly IUsageStorage _usageStorage;
    private readonly ISessionStateProvider _sessionStateProvider;
    private readonly IIdleStateProvider _idleStateProvider;
    private readonly IBlockingService _blockingService;
    private readonly IEventLog _eventLog;
    private readonly IClock _clock;
    private readonly UsageCalculator _calculator;

    public AgentEngine(
        IPolicyStorage policyStorage,
        IUsageStorage usageStorage,
        ISessionStateProvider sessionStateProvider,
        IIdleStateProvider idleStateProvider,
        IBlockingService blockingService,
        IEventLog eventLog,
        IClock clock,
        UsageCalculator calculator)
    {
        _policyStorage = policyStorage;
        _usageStorage = usageStorage;
        _sessionStateProvider = sessionStateProvider;
        _idleStateProvider = idleStateProvider;
        _blockingService = blockingService;
        _eventLog = eventLog;
        _clock = clock;
        _calculator = calculator;
    }

    public async Task<AgentStatus> TickAsync(CancellationToken cancellationToken)
    {
        var policy = await _policyStorage.LoadAsync(cancellationToken);
        var usage = await _usageStorage.LoadAsync(cancellationToken);
        var session = await _sessionStateProvider.GetCurrentAsync(cancellationToken);
        var idle = await _idleStateProvider.GetCurrentAsync(cancellationToken);

        var resetUsage = _calculator.ResetIfDateChanged(usage, _clock.LocalDate);
        if (resetUsage != usage)
        {
            usage = resetUsage;
            await _eventLog.AppendAsync(new EventLogItem
            {
                Timestamp = _clock.UtcNow,
                EventType = "DailyUsageReset",
                Message = "Daily usage was reset because local date changed."
            }, cancellationToken);
        }

        if (_calculator.ShouldCountTime(session, idle, policy, usage))
        {
            usage = _calculator.IncrementUsedTime(usage);
        }

        var remaining = _calculator.CalculateRemainingSeconds(policy, usage);

        if (usage.IsManualLocked && session.IsUserLoggedIn && !session.IsLocked)
        {
            await _usageStorage.SaveAsync(usage, cancellationToken);
            await _eventLog.AppendAsync(new EventLogItem
            {
                Timestamp = _clock.UtcNow,
                EventType = "ManualLockApplied",
                Message = "Manual lock is active. Locking workstation."
            }, cancellationToken);
            await _blockingService.LockAsync(cancellationToken);
            return BuildStatus(policy, usage, session, idle, remaining, shouldBlock: true);
        }

        var shouldBlock = remaining <= 0 && session.IsUserLoggedIn && !session.IsLocked;

        if (shouldBlock)
        {
            await _usageStorage.SaveAsync(usage, cancellationToken);
            await _eventLog.AppendAsync(new EventLogItem
            {
                Timestamp = _clock.UtcNow,
                EventType = "LimitExceeded",
                Message = "Daily limit is exhausted. Locking workstation."
            }, cancellationToken);
            await _blockingService.LockAsync(cancellationToken);
        }
        else
        {
            await _usageStorage.SaveAsync(usage, cancellationToken);
        }

        return BuildStatus(policy, usage, session, idle, remaining, shouldBlock);
    }

    public async Task<AgentStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        var policy = await _policyStorage.LoadAsync(cancellationToken);
        var usage = _calculator.ResetIfDateChanged(
            await _usageStorage.LoadAsync(cancellationToken),
            _clock.LocalDate);
        var session = await _sessionStateProvider.GetCurrentAsync(cancellationToken);
        var idle = await _idleStateProvider.GetCurrentAsync(cancellationToken);
        var remaining = _calculator.CalculateRemainingSeconds(policy, usage);

        return BuildStatus(policy, usage, session, idle, remaining, shouldBlock: false);
    }

    public async Task ExtendTimeAsync(int extraSeconds, string? reason, CancellationToken cancellationToken)
    {
        var usage = await _usageStorage.LoadAsync(cancellationToken);
        usage = _calculator.ResetIfDateChanged(usage, _clock.LocalDate);
        usage = _calculator.ExtendTime(usage, extraSeconds);
        await _usageStorage.SaveAsync(usage, cancellationToken);

        await _eventLog.AppendAsync(new EventLogItem
        {
            Timestamp = _clock.UtcNow,
            EventType = "TimeExtended",
            Message = reason ?? $"Extra time added: {extraSeconds} seconds.",
            Data = new Dictionary<string, object?> { ["extraSeconds"] = extraSeconds }
        }, cancellationToken);
    }


    public async Task ManualLockAsync(CancellationToken cancellationToken)
    {
        var usage = await _usageStorage.LoadAsync(cancellationToken);
        usage = usage with { IsManualLocked = true };
        await _usageStorage.SaveAsync(usage, cancellationToken);

        await _eventLog.AppendAsync(new EventLogItem
        {
            Timestamp = _clock.UtcNow,
            EventType = "ManualLock",
            Message = "Manual lock command was received."
        }, cancellationToken);

        await _blockingService.LockAsync(cancellationToken);
    }

    public async Task ManualUnlockAsync(CancellationToken cancellationToken)
    {
        var usage = await _usageStorage.LoadAsync(cancellationToken);
        usage = usage with { IsManualLocked = false };
        await _usageStorage.SaveAsync(usage, cancellationToken);

        await _eventLog.AppendAsync(new EventLogItem
        {
            Timestamp = _clock.UtcNow,
            EventType = "ManualUnlock",
            Message = "Manual lock flag was cleared."
        }, cancellationToken);
    }

    private static AgentStatus BuildStatus(
        PolicyConfig policy,
        UsageState usage,
        SessionState session,
        IdleState idle,
        int remaining,
        bool shouldBlock)
    {
        var state = usage.IsManualLocked
            ? BlockingState.ManualLocked
            : shouldBlock
            ? BlockingState.LimitExceeded
            : remaining <= 0
                ? BlockingState.Locked
                : idle.IsIdle
                    ? BlockingState.Idle
                    : BlockingState.Active;

        return new AgentStatus
        {
            DailyLimitSeconds = policy.DailyLimitSeconds,
            UsedTodaySeconds = usage.UsedTodaySeconds,
            ExtraTimeSeconds = usage.ExtraTimeSeconds,
            RemainingSeconds = remaining,
            IsUserLoggedIn = session.IsUserLoggedIn,
            IsLocked = session.IsLocked,
            IsIdle = idle.IsIdle,
            State = state
        };
    }
}
