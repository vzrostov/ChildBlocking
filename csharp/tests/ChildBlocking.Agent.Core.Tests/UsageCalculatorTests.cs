using ChildBlocking.Agent.Core.Services;
using ChildBlocking.Shared.Models;
using FluentAssertions;
using Xunit;

namespace ChildBlocking.Agent.Core.Tests;

public sealed class UsageCalculatorTests
{
    private readonly UsageCalculator _calculator = new();

    [Fact]
    public void CalculateRemainingSeconds_ReturnsLimitMinusUsed()
    {
        var policy = new PolicyConfig { DailyLimitSeconds = 7200 };
        var usage = new UsageState { UsedTodaySeconds = 1800 };

        var remaining = _calculator.CalculateRemainingSeconds(policy, usage);

        remaining.Should().Be(5400);
    }

    [Fact]
    public void CalculateRemainingSeconds_IncludesExtraTime()
    {
        var policy = new PolicyConfig { DailyLimitSeconds = 7200 };
        var usage = new UsageState
        {
            UsedTodaySeconds = 5400,
            ExtraTimeSeconds = 1800
        };

        var remaining = _calculator.CalculateRemainingSeconds(policy, usage);

        remaining.Should().Be(3600);
    }

    [Fact]
    public void ShouldCountTime_WhenUserActive_ReturnsTrue()
    {
        var result = _calculator.ShouldCountTime(
            SessionState.Active,
            IdleState.Active,
            new PolicyConfig { DailyLimitSeconds = 60 },
            new UsageState { UsedTodaySeconds = 0 });

        result.Should().BeTrue();
    }

    [Fact]
    public void ShouldCountTime_WhenSessionLocked_ReturnsFalse()
    {
        var session = SessionState.Active with { IsLocked = true };

        var result = _calculator.ShouldCountTime(
            session,
            IdleState.Active,
            new PolicyConfig { DailyLimitSeconds = 60 },
            new UsageState { UsedTodaySeconds = 0 });

        result.Should().BeFalse();
    }

    [Fact]
    public void ShouldCountTime_WhenIdle_ReturnsFalse()
    {
        var idle = new IdleState { IsIdle = true, IdleTime = TimeSpan.FromMinutes(10) };

        var result = _calculator.ShouldCountTime(
            SessionState.Active,
            idle,
            new PolicyConfig { DailyLimitSeconds = 60 },
            new UsageState { UsedTodaySeconds = 0 });

        result.Should().BeFalse();
    }

    [Fact]
    public void ShouldCountTime_WhenSleeping_ReturnsFalse()
    {
        var session = SessionState.Active with { IsSleeping = true };

        var result = _calculator.ShouldCountTime(
            session,
            IdleState.Active,
            new PolicyConfig { DailyLimitSeconds = 60 },
            new UsageState { UsedTodaySeconds = 0 });

        result.Should().BeFalse();
    }

    [Fact]
    public void ShouldCountTime_WhenNoRemainingTime_ReturnsFalse()
    {
        var result = _calculator.ShouldCountTime(
            SessionState.Active,
            IdleState.Active,
            new PolicyConfig { DailyLimitSeconds = 60 },
            new UsageState { UsedTodaySeconds = 60 });

        result.Should().BeFalse();
    }

    [Fact]
    public void ResetIfDateChanged_WhenDateChanged_ResetsUsedAndExtraTime()
    {
        var oldDate = new DateOnly(2026, 6, 2);
        var newDate = new DateOnly(2026, 6, 3);
        var usage = new UsageState
        {
            Date = oldDate,
            UsedTodaySeconds = 100,
            ExtraTimeSeconds = 50,
            WarningsShown = ["5m"]
        };

        var result = _calculator.ResetIfDateChanged(usage, newDate);

        result.Date.Should().Be(newDate);
        result.UsedTodaySeconds.Should().Be(0);
        result.ExtraTimeSeconds.Should().Be(0);
        result.WarningsShown.Should().BeEmpty();
    }

    [Fact]
    public void ExtendTime_AddsExtraSeconds()
    {
        var usage = new UsageState { ExtraTimeSeconds = 60 };

        var result = _calculator.ExtendTime(usage, 120);

        result.ExtraTimeSeconds.Should().Be(180);
    }
}
