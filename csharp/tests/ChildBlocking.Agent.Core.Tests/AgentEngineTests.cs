using ChildBlocking.Agent.Core.Abstractions;
using ChildBlocking.Agent.Core.Services;
using ChildBlocking.Shared.Models;
using FluentAssertions;
using Xunit;

namespace ChildBlocking.Agent.Core.Tests;

public sealed class AgentEngineTests
{
    [Fact]
    public async Task Tick_WhenActive_IncrementsUsedTime()
    {
        var fixture = new EngineFixture
        {
            Policy = new PolicyConfig { DailyLimitSeconds = 60 },
            Usage = new UsageState { Date = new DateOnly(2026, 6, 3), UsedTodaySeconds = 0 },
            Session = SessionState.Active,
            Idle = IdleState.Active
        };

        var status = await fixture.Engine.TickAsync(CancellationToken.None);

        fixture.Usage.UsedTodaySeconds.Should().Be(1);
        status.UsedTodaySeconds.Should().Be(1);
        status.RemainingSeconds.Should().Be(59);
        fixture.Blocking.LockCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Tick_WhenIdle_DoesNotIncrementUsedTime()
    {
        var fixture = new EngineFixture
        {
            Policy = new PolicyConfig { DailyLimitSeconds = 60 },
            Usage = new UsageState { Date = new DateOnly(2026, 6, 3), UsedTodaySeconds = 0 },
            Session = SessionState.Active,
            Idle = new IdleState { IsIdle = true, IdleTime = TimeSpan.FromMinutes(10) }
        };

        await fixture.Engine.TickAsync(CancellationToken.None);

        fixture.Usage.UsedTodaySeconds.Should().Be(0);
        fixture.Blocking.LockCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Tick_WhenLocked_DoesNotIncrementUsedTime()
    {
        var fixture = new EngineFixture
        {
            Policy = new PolicyConfig { DailyLimitSeconds = 60 },
            Usage = new UsageState { Date = new DateOnly(2026, 6, 3), UsedTodaySeconds = 0 },
            Session = SessionState.Active with { IsLocked = true },
            Idle = IdleState.Active
        };

        await fixture.Engine.TickAsync(CancellationToken.None);

        fixture.Usage.UsedTodaySeconds.Should().Be(0);
        fixture.Blocking.LockCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Tick_WhenLimitExceeded_CallsBlockingService()
    {
        var fixture = new EngineFixture
        {
            Policy = new PolicyConfig { DailyLimitSeconds = 1 },
            Usage = new UsageState { Date = new DateOnly(2026, 6, 3), UsedTodaySeconds = 1 },
            Session = SessionState.Active,
            Idle = IdleState.Active
        };

        var status = await fixture.Engine.TickAsync(CancellationToken.None);

        fixture.Blocking.LockCallCount.Should().Be(1);
        status.State.Should().Be(BlockingState.LimitExceeded);
    }

    [Fact]
    public async Task Tick_WhenLimitExceededAndSessionAlreadyLocked_DoesNotCallBlockingAgain()
    {
        var fixture = new EngineFixture
        {
            Policy = new PolicyConfig { DailyLimitSeconds = 1 },
            Usage = new UsageState { Date = new DateOnly(2026, 6, 3), UsedTodaySeconds = 1 },
            Session = SessionState.Active with { IsLocked = true },
            Idle = IdleState.Active
        };

        await fixture.Engine.TickAsync(CancellationToken.None);

        fixture.Blocking.LockCallCount.Should().Be(0);
    }

    [Fact]
    public async Task Tick_WhenDateChanged_ResetsUsage()
    {
        var fixture = new EngineFixture
        {
            Policy = new PolicyConfig { DailyLimitSeconds = 60 },
            Usage = new UsageState
            {
                Date = new DateOnly(2026, 6, 2),
                UsedTodaySeconds = 30,
                ExtraTimeSeconds = 10
            },
            Session = SessionState.Active,
            Idle = IdleState.Active
        };

        await fixture.Engine.TickAsync(CancellationToken.None);

        fixture.Usage.Date.Should().Be(new DateOnly(2026, 6, 3));
        fixture.Usage.UsedTodaySeconds.Should().Be(1);
        fixture.Usage.ExtraTimeSeconds.Should().Be(0);
    }

    [Fact]
    public async Task ExtendTime_AddsExtraSecondsAndWritesEvent()
    {
        var fixture = new EngineFixture
        {
            Usage = new UsageState { Date = new DateOnly(2026, 6, 3), ExtraTimeSeconds = 60 }
        };

        await fixture.Engine.ExtendTimeAsync(120, "test", CancellationToken.None);

        fixture.Usage.ExtraTimeSeconds.Should().Be(180);
        fixture.EventLog.Items.Should().ContainSingle(x => x.EventType == "TimeExtended");
    }

    private sealed class EngineFixture
    {
        public PolicyConfig Policy { get; set; } = new() { DailyLimitSeconds = 60 };
        public UsageState Usage { get; set; } = new() { Date = new DateOnly(2026, 6, 3) };
        public SessionState Session { get; set; } = SessionState.Active;
        public IdleState Idle { get; set; } = IdleState.Active;
        public FakeBlockingService Blocking { get; } = new();
        public FakeEventLog EventLog { get; } = new();

        public AgentEngine Engine => new(
            new FakePolicyStorage(() => Policy, value => Policy = value),
            new FakeUsageStorage(() => Usage, value => Usage = value),
            new FakeSessionStateProvider(() => Session),
            new FakeIdleStateProvider(() => Idle),
            Blocking,
            EventLog,
            new FixedClock(new DateOnly(2026, 6, 3)),
            new UsageCalculator());
    }

    private sealed class FakePolicyStorage : IPolicyStorage
    {
        private readonly Func<PolicyConfig> _get;
        private readonly Action<PolicyConfig> _set;

        public FakePolicyStorage(Func<PolicyConfig> get, Action<PolicyConfig> set)
        {
            _get = get;
            _set = set;
        }

        public Task<PolicyConfig> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(_get());
        public Task SaveAsync(PolicyConfig config, CancellationToken cancellationToken)
        {
            _set(config);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUsageStorage : IUsageStorage
    {
        private readonly Func<UsageState> _get;
        private readonly Action<UsageState> _set;

        public FakeUsageStorage(Func<UsageState> get, Action<UsageState> set)
        {
            _get = get;
            _set = set;
        }

        public Task<UsageState> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(_get());
        public Task SaveAsync(UsageState state, CancellationToken cancellationToken)
        {
            _set(state);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSessionStateProvider : ISessionStateProvider
    {
        private readonly Func<SessionState> _get;
        public FakeSessionStateProvider(Func<SessionState> get) => _get = get;
        public Task<SessionState> GetCurrentAsync(CancellationToken cancellationToken) => Task.FromResult(_get());
    }

    private sealed class FakeIdleStateProvider : IIdleStateProvider
    {
        private readonly Func<IdleState> _get;
        public FakeIdleStateProvider(Func<IdleState> get) => _get = get;
        public Task<IdleState> GetCurrentAsync(CancellationToken cancellationToken) => Task.FromResult(_get());
    }

    private sealed class FakeBlockingService : IBlockingService
    {
        public int LockCallCount { get; private set; }
        public Task LockAsync(CancellationToken cancellationToken)
        {
            LockCallCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeEventLog : IEventLog
    {
        public List<EventLogItem> Items { get; } = [];
        public Task AppendAsync(EventLogItem item, CancellationToken cancellationToken)
        {
            Items.Add(item);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<EventLogItem>> ReadLatestAsync(int count, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<EventLogItem>>(Items.TakeLast(count).ToArray());
        }
    }

    private sealed class FixedClock : IClock
    {
        public FixedClock(DateOnly localDate)
        {
            LocalDate = localDate;
        }

        public DateTimeOffset UtcNow { get; } = new(2026, 6, 3, 12, 0, 0, TimeSpan.Zero);
        public DateOnly LocalDate { get; }
    }
}
