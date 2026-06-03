using System.Net.Http.Json;
using ChildBlocking.Shared.Dto;

var endpoint = args.Length > 0 ? args[0] : "http://localhost:5055/status";
using var http = new HttpClient();

Console.WriteLine("ChildBlocking Status UI placeholder");
Console.WriteLine($"Reading status from: {endpoint}");
Console.WriteLine("Press Ctrl+C to exit.");
Console.WriteLine();

while (true)
{
    try
    {
        var status = await http.GetFromJsonAsync<AgentStatusDto>(endpoint);
        if (status is not null)
        {
            Console.Clear();
            Console.WriteLine("ChildBlocking");
            Console.WriteLine("-------------");
            Console.WriteLine($"Remaining: {Format(status.RemainingSeconds)} / {Format(status.DailyLimitSeconds + status.ExtraTimeSeconds)}");
            Console.WriteLine($"Used today: {Format(status.UsedTodaySeconds)}");
            Console.WriteLine($"State:      {status.State}");
            Console.WriteLine($"Idle:       {status.IsIdle}");
            Console.WriteLine($"Locked:     {status.IsLocked}");
        }
    }
    catch (Exception ex)
    {
        Console.Clear();
        Console.WriteLine("ChildBlocking");
        Console.WriteLine("-------------");
        Console.WriteLine("Unable to read agent status.");
        Console.WriteLine(ex.Message);
    }

    await Task.Delay(TimeSpan.FromSeconds(3));
}

static string Format(int seconds)
{
    var value = TimeSpan.FromSeconds(Math.Max(0, seconds));
    return $"{(int)value.TotalHours:00}:{value.Minutes:00}";
}
