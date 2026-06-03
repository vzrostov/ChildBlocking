using ChildBlocking.Agent.Core.Abstractions;
using ChildBlocking.Agent.Core.Services;
using ChildBlocking.Agent.Core.Storage;
using ChildBlocking.Agent.Service;
using ChildBlocking.Agent.Windows;

var builder = Host.CreateApplicationBuilder(args);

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
builder.Services.AddSingleton<IBlockingService, WindowsBlockingService>();
builder.Services.AddSingleton<AgentEngine>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
