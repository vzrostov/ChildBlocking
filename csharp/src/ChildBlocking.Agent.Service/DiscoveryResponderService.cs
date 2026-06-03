using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using ChildBlocking.Shared.Dto;

namespace ChildBlocking.Agent.Service;

public sealed class DiscoveryResponderService : BackgroundService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<DiscoveryResponderService> _logger;

    public DiscoveryResponderService(
        IConfiguration configuration,
        ILogger<DiscoveryResponderService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var discoveryPort = _configuration.GetValue<int>("ChildBlocking:DiscoveryPort", 5056);
        var httpPort = _configuration.GetValue<int>("ChildBlocking:HttpPort", 5055);

        using var udp = new UdpClient(discoveryPort)
        {
            EnableBroadcast = true
        };

        _logger.LogInformation("Discovery responder listening on UDP {Port}.", discoveryPort);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await udp.ReceiveAsync(stoppingToken);
                var text = Encoding.UTF8.GetString(result.Buffer);
                var request = JsonSerializer.Deserialize<DiscoveryRequest>(text, new JsonSerializerOptions(JsonSerializerDefaults.Web));

                if (request?.Type != "ChildBlocking.DiscoveryRequest")
                {
                    continue;
                }

                var response = new DiscoveryResponse
                {
                    DeviceName = Environment.MachineName,
                    Host = GetLocalIpAddress(),
                    Port = httpPort,
                    AgentVersion = "0.2.0"
                };

                var responseJson = JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web));
                var bytes = Encoding.UTF8.GetBytes(responseJson);
                await udp.SendAsync(bytes, result.RemoteEndPoint, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Discovery responder error.");
            }
        }
    }

    private static string GetLocalIpAddress()
    {
        try
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            var address = host.AddressList.FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork);
            return address?.ToString() ?? "127.0.0.1";
        }
        catch
        {
            return "127.0.0.1";
        }
    }
}
