using ChildBlocking.Shared.Models;

namespace ChildBlocking.Agent.Core.Services;

public sealed class UsageCalculator
{
    public int CalculateRemainingSeconds(PolicyConfig policy, UsageState usage)
    {
        return policy.DailyLimitSeconds + usage.ExtraTimeSeconds - usage.UsedTodaySeconds;
    }

    public bool ShouldCountTime(
        SessionState session,
        IdleState idle,
        PolicyConfig policy,
        UsageState usage)
    {
        var remaining = CalculateRemainingSeconds(policy, usage);

        return session.IsUserLoggedIn
            && !session.IsLocked
            && !session.IsSleeping
            && !idle.IsIdle
            && remaining > 0
            && !usage.IsManualLocked;
    }

    public UsageState ResetIfDateChanged(UsageState usage, DateOnly currentDate)
    {
        if (usage.Date == currentDate)
        {
            return usage;
        }

        return usage with
        {
            Date = currentDate,
            UsedTodaySeconds = 0,
            ExtraTimeSeconds = 0,
            IsManualLocked = false,
            WarningsShown = []
        };
    }

    public UsageState IncrementUsedTime(UsageState usage, int seconds = 1)
    {
        if (seconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), "Increment cannot be negative.");
        }

        return usage with { UsedTodaySeconds = usage.UsedTodaySeconds + seconds };
    }

    public UsageState ExtendTime(UsageState usage, int extraSeconds)
    {
        if (extraSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(extraSeconds), "Extra time must be positive.");
        }

        return usage with { ExtraTimeSeconds = usage.ExtraTimeSeconds + extraSeconds };
    }
}
