using ChildBlocking.Agent.Core.Storage;
using ChildBlocking.Shared.Models;
using FluentAssertions;
using Xunit;

namespace ChildBlocking.Agent.Core.Tests;

public sealed class JsonStorageTests
{
    [Fact]
    public async Task JsonPolicyStorage_CreatesDefaultConfig_WhenFileMissing()
    {
        using var temp = new TempDirectory();
        var storage = new JsonPolicyStorage(new JsonFileOptions { DataDirectory = temp.Path });

        var config = await storage.LoadAsync(CancellationToken.None);

        config.SchemaVersion.Should().Be(1);
        File.Exists(System.IO.Path.Combine(temp.Path, "config.json")).Should().BeTrue();
    }

    [Fact]
    public async Task JsonUsageStorage_RoundtripsUsageState()
    {
        using var temp = new TempDirectory();
        var storage = new JsonUsageStorage(new JsonFileOptions { DataDirectory = temp.Path });
        var state = new UsageState
        {
            Date = new DateOnly(2026, 6, 3),
            UsedTodaySeconds = 123,
            ExtraTimeSeconds = 456,
            WarningsShown = ["5m"]
        };

        await storage.SaveAsync(state, CancellationToken.None);
        var loaded = await storage.LoadAsync(CancellationToken.None);

        loaded.Should().BeEquivalentTo(state);
    }

    [Fact]
    public async Task JsonEventLog_AppendsAndReadsLatestEvents()
    {
        using var temp = new TempDirectory();
        var eventLog = new JsonEventLog(new JsonFileOptions { DataDirectory = temp.Path });

        await eventLog.AppendAsync(new EventLogItem { EventType = "First" }, CancellationToken.None);
        await eventLog.AppendAsync(new EventLogItem { EventType = "Second" }, CancellationToken.None);

        var latest = await eventLog.ReadLatestAsync(1, CancellationToken.None);

        latest.Should().ContainSingle();
        latest[0].EventType.Should().Be("Second");
    }

    private sealed class TempDirectory : IDisposable
    {
        public TempDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ChildBlockingTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}
