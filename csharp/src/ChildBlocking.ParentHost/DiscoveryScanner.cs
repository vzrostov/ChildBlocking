using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using ChildBlocking.Shared.Dto;

namespace ChildBlocking.ParentHost;

public sealed class DiscoveryScanner
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<DiscoveryScanner> _logger;

    public DiscoveryScanner(IConfiguration configuration, ILogger<DiscoveryScanner> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<IReadOnlyList<DiscoveryResponse>> ScanAsync(CancellationToken cancellationToken)
    {
        var port = _configuration.GetValue<int>("ChildBlocking:DiscoveryPort", 5056);
        var timeoutSeconds = _configuration.GetValue<int>("ChildBlocking:DiscoveryTimeoutSeconds", 2);

        using var udp = new UdpClient
        {
            EnableBroadcast = true
        };

        var request = new DiscoveryRequest();
        var json = JsonSerializer.Serialize(request, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var bytes = Encoding.UTF8.GetBytes(json);

        await udp.SendAsync(bytes, new IPEndPoint(IPAddress.Broadcast, port), cancellationToken);

        var responses = new List<DiscoveryResponse>();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        while (!timeoutCts.IsCancellationRequested)
        {
            try
            {
                var result = await udp.ReceiveAsync(timeoutCts.Token);
                var text = Encoding.UTF8.GetString(result.Buffer);
                var response = JsonSerializer.Deserialize<DiscoveryResponse>(
                    text,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));

                if (response?.Type == "ChildBlocking.DiscoveryResponse")
                {
                    var host = string.IsNullOrWhiteSpace(response.Host)
                        ? result.RemoteEndPoint.Address.ToString()
                        : response.Host;

                    responses.Add(response with { Host = host });
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Invalid discovery response ignored.");
            }
        }

        return responses
            .GroupBy(x => $"{x.Host}:{x.Port}")
            .Select(x => x.First())
            .ToList();
    }
}
