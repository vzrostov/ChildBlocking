using System.Net.Http.Json;
using ChildBlocking.Shared.Dto;
using ChildBlocking.Shared.Models;

namespace ChildBlocking.ParentHost;

public sealed class HttpAgentClient : IAgentClient
{
    private readonly IHttpClientFactory _httpClientFactory;

    public HttpAgentClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<AgentStatusDto> GetStatusAsync(ChildDeviceConfig child, CancellationToken ct)
    {
        return await GetAsync<AgentStatusDto>(child, "/status", ct);
    }

    public async Task<PolicyConfig> GetConfigAsync(ChildDeviceConfig child, CancellationToken ct)
    {
        return await GetAsync<PolicyConfig>(child, "/config", ct);
    }

    public async Task SetConfigAsync(ChildDeviceConfig child, PolicyConfig config, CancellationToken ct)
    {
        var http = CreateClient(child);
        var response = await http.PutAsJsonAsync("/config", config, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task ExtendAsync(ChildDeviceConfig child, ExtendTimeRequest request, CancellationToken ct)
    {
        var http = CreateClient(child);
        var response = await http.PostAsJsonAsync("/extend", request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task LockAsync(ChildDeviceConfig child, CancellationToken ct)
    {
        var http = CreateClient(child);
        var response = await http.PostAsync("/lock", content: null, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task UnlockAsync(ChildDeviceConfig child, CancellationToken ct)
    {
        var http = CreateClient(child);
        var response = await http.PostAsync("/unlock", content: null, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<EventLogItem>> GetEventsAsync(ChildDeviceConfig child, CancellationToken ct)
    {
        return await GetAsync<List<EventLogItem>>(child, "/events", ct);
    }

    private async Task<T> GetAsync<T>(ChildDeviceConfig child, string path, CancellationToken ct)
    {
        var http = CreateClient(child);
        var result = await http.GetFromJsonAsync<T>(path, ct);
        return result ?? throw new InvalidOperationException($"Agent returned empty response for {path}.");
    }

    private HttpClient CreateClient(ChildDeviceConfig child)
    {
        var http = _httpClientFactory.CreateClient();
        http.BaseAddress = new Uri($"http://{child.Host}:{child.Port}");
        http.Timeout = TimeSpan.FromSeconds(5);
        return http;
    }
}
