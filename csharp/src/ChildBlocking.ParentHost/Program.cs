using ChildBlocking.ParentHost;
using ChildBlocking.Shared.Dto;
using ChildBlocking.Shared.Models;

var builder = WebApplication.CreateBuilder(args);

var dataDirectory = builder.Configuration["ChildBlocking:DataDirectory"] ?? "./data";
var fullDataDirectory = Path.GetFullPath(dataDirectory);
Directory.CreateDirectory(fullDataDirectory);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyHeader()
            .AllowAnyMethod()
            .AllowAnyOrigin();
    });
});

builder.Services.AddHttpClient();
builder.Services.AddSingleton<IParentConfigStorage>(_ =>
    new JsonParentConfigStorage(Path.Combine(fullDataDirectory, "parent-config.json")));
builder.Services.AddSingleton<IAgentClient, HttpAgentClient>();
builder.Services.AddSingleton<DiscoveryScanner>();

var app = builder.Build();
app.UseCors();

app.MapGet("/api/children", async (IParentConfigStorage storage, CancellationToken ct) =>
{
    var config = await storage.LoadAsync(ct);
    return Results.Ok(config.Children);
});

app.MapPost("/api/children", async (
    ChildDeviceConfig child,
    IParentConfigStorage storage,
    CancellationToken ct) =>
{
    var config = await storage.LoadAsync(ct);
    var childToAdd = child with
    {
        Id = string.IsNullOrWhiteSpace(child.Id) ? Guid.NewGuid().ToString("N") : child.Id
    };

    var children = config.Children
        .Where(x => x.Id != childToAdd.Id)
        .Append(childToAdd)
        .ToList();

    await storage.SaveAsync(config with { Children = children }, ct);
    return Results.Ok(childToAdd);
});

app.MapDelete("/api/children/{id}", async (
    string id,
    IParentConfigStorage storage,
    CancellationToken ct) =>
{
    var config = await storage.LoadAsync(ct);
    var children = config.Children.Where(x => x.Id != id).ToList();
    await storage.SaveAsync(config with { Children = children }, ct);
    return Results.NoContent();
});

app.MapGet("/api/children/{id}/status", async (
    string id,
    IParentConfigStorage storage,
    IAgentClient client,
    CancellationToken ct) =>
{
    var child = await FindChildAsync(id, storage, ct);
    return child is null ? Results.NotFound() : Results.Ok(await client.GetStatusAsync(child, ct));
});

app.MapGet("/api/children/{id}/config", async (
    string id,
    IParentConfigStorage storage,
    IAgentClient client,
    CancellationToken ct) =>
{
    var child = await FindChildAsync(id, storage, ct);
    return child is null ? Results.NotFound() : Results.Ok(await client.GetConfigAsync(child, ct));
});

app.MapPut("/api/children/{id}/config", async (
    string id,
    PolicyConfig config,
    IParentConfigStorage storage,
    IAgentClient client,
    CancellationToken ct) =>
{
    var child = await FindChildAsync(id, storage, ct);
    if (child is null) return Results.NotFound();
    await client.SetConfigAsync(child, config, ct);
    return Results.Ok();
});

app.MapPost("/api/children/{id}/extend", async (
    string id,
    ExtendTimeRequest request,
    IParentConfigStorage storage,
    IAgentClient client,
    CancellationToken ct) =>
{
    var child = await FindChildAsync(id, storage, ct);
    if (child is null) return Results.NotFound();
    await client.ExtendAsync(child, request, ct);
    return Results.Ok(new ManualCommandResponse { Success = true });
});

app.MapPost("/api/children/{id}/lock", async (
    string id,
    IParentConfigStorage storage,
    IAgentClient client,
    CancellationToken ct) =>
{
    var child = await FindChildAsync(id, storage, ct);
    if (child is null) return Results.NotFound();
    await client.LockAsync(child, ct);
    return Results.Ok(new ManualCommandResponse { Success = true });
});

app.MapPost("/api/children/{id}/unlock", async (
    string id,
    IParentConfigStorage storage,
    IAgentClient client,
    CancellationToken ct) =>
{
    var child = await FindChildAsync(id, storage, ct);
    if (child is null) return Results.NotFound();
    await client.UnlockAsync(child, ct);
    return Results.Ok(new ManualCommandResponse { Success = true });
});

app.MapGet("/api/children/{id}/events", async (
    string id,
    IParentConfigStorage storage,
    IAgentClient client,
    CancellationToken ct) =>
{
    var child = await FindChildAsync(id, storage, ct);
    return child is null ? Results.NotFound() : Results.Ok(await client.GetEventsAsync(child, ct));
});

app.MapGet("/api/discovery", async (
    DiscoveryScanner scanner,
    CancellationToken ct) =>
{
    return Results.Ok(await scanner.ScanAsync(ct));
});

app.MapPost("/api/children/{id}/pair", (string id) =>
{
    // Post-MVP placeholder. MVP has no pairing/auth enforcement.
    return Results.Ok(new ManualCommandResponse
    {
        Success = true,
        Message = "Pairing is a post-MVP placeholder. No authorization is enforced in MVP."
    });
});

app.Run();

static async Task<ChildDeviceConfig?> FindChildAsync(
    string id,
    IParentConfigStorage storage,
    CancellationToken ct)
{
    var config = await storage.LoadAsync(ct);
    return config.Children.FirstOrDefault(x => x.Id == id);
}

public partial class Program;
