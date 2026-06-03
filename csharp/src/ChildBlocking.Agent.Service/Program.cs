using ChildBlocking.Agent.Core.Abstractions;
using ChildBlocking.Agent.Core.Services;
using ChildBlocking.Agent.Core.Storage;
using ChildBlocking.Agent.Service;
using ChildBlocking.Agent.Windows;
using ChildBlocking.Shared.Dto;
using ChildBlocking.Shared.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "ChildBlocking Agent";
});

var dataDirectory = builder.Configuration["ChildBlocking:DataDirectory"]
    ?? Path.Combine(AppContext.BaseDirectory, "data");

builder.Services.AddSingleton(new JsonFileOptions { DataDirectory = dataDirectory });
builder.Services.AddSingleton<UsageCalculator>();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IPolicyStorage, JsonPolicyStorage>();
builder.Services.AddSingleton<IUsageStorage, JsonUsageStorage>();
builder.Services.AddSingleton<IEventLog, JsonEventLog>();
builder.Services.AddSingleton<ISessionStateProvider, WindowsSessionStateProvider>();
builder.Services.AddSingleton<IIdleStateProvider>(_ => new WindowsIdleStateProvider(TimeSpan.FromMinutes(5)));

if (builder.Configuration.GetValue<bool>("ChildBlocking:EnableRealBlocking", false))
{
	builder.Services.AddSingleton<IBlockingService, WindowsBlockingService>();
}
else
{
	builder.Services.AddSingleton<IBlockingService, LoggingOnlyBlockingService>();
}

builder.Services.AddSingleton<AgentEngine>();
builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<DiscoveryResponderService>();

var app = builder.Build();

app.MapGet("/status", async (AgentEngine engine, CancellationToken ct) =>
{
	var status = await engine.GetStatusAsync(ct);
	return Results.Ok(ToDto(status));
});

app.MapGet("/config", async (IPolicyStorage storage, CancellationToken ct) =>
{
	var config = await storage.LoadAsync(ct);
	return Results.Ok(config);
});

app.MapPut("/config", async (
	PolicyConfig config,
	IPolicyStorage storage,
	IEventLog eventLog,
	IClock clock,
	CancellationToken ct) =>
{
	await storage.SaveAsync(config, ct);
	await eventLog.AppendAsync(new EventLogItem
	{
		Timestamp = clock.UtcNow,
		EventType = "ConfigChanged",
		Message = "Policy config was changed through Agent API."
	}, ct);

	return Results.Ok();
});

app.MapPost("/extend", async (
	ExtendTimeRequest request,
	AgentEngine engine,
	CancellationToken ct) =>
{
	await engine.ExtendTimeAsync(request.ExtraSeconds, request.Reason, ct);
	return Results.Ok(new ManualCommandResponse { Success = true });
});

app.MapPost("/lock", async (AgentEngine engine, CancellationToken ct) =>
{
	await engine.ManualLockAsync(ct);
	return Results.Ok(new ManualCommandResponse { Success = true });
});

app.MapPost("/unlock", async (AgentEngine engine, CancellationToken ct) =>
{
	await engine.ManualUnlockAsync(ct);
	return Results.Ok(new ManualCommandResponse { Success = true });
});

app.MapGet("/events", async (IEventLog eventLog, CancellationToken ct) =>
{
	return Results.Ok(await eventLog.ReadLatestAsync(100, ct));
});

app.Run();

static AgentStatusDto ToDto(AgentStatus status)
{
	return new AgentStatusDto
	{
		DailyLimitSeconds = status.DailyLimitSeconds,
		UsedTodaySeconds = status.UsedTodaySeconds,
		ExtraTimeSeconds = status.ExtraTimeSeconds,
		RemainingSeconds = status.RemainingSeconds,
		IsLocked = status.IsLocked,
		IsIdle = status.IsIdle,
		IsUserLoggedIn = status.IsUserLoggedIn,
		State = status.State.ToString()
	};
}

public partial class Program;
