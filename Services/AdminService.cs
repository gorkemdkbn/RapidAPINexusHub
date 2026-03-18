using NexusHub.Models;
using System.Collections.Concurrent;

namespace NexusHub.Services;

public interface IAdminService
{
    void TrackRequest(string endpoint, int statusCode, double latencyMs, string ip);
    AdminStats GetStats();
}

public class AdminService : IAdminService
{
    private readonly ConcurrentQueue<RecentRequest> _requests = new();
    private readonly ConcurrentDictionary<string, (int calls, double totalLatency, int errors)> _stats = new();

    public void TrackRequest(string endpoint, int statusCode, double latencyMs, string ip)
    {
        _requests.Enqueue(new RecentRequest
        {
            Endpoint = endpoint,
            StatusCode = statusCode,
            Latency = Math.Round(latencyMs, 2),
            Timestamp = DateTime.UtcNow.ToString("o"),
            IpAddress = MaskIp(ip)
        });
        while (_requests.Count > 500) _requests.TryDequeue(out _);

        var cat = Category(endpoint);
        _stats.AddOrUpdate(cat,
            (1, latencyMs, statusCode >= 400 ? 1 : 0),
            (_, old) => (old.calls + 1, old.totalLatency + latencyMs, old.errors + (statusCode >= 400 ? 1 : 0)));
    }

    public AdminStats GetStats()
    {
        var reqs = _requests.OrderByDescending(r => r.Timestamp).Take(50).ToList();
        var usage = _stats.Select(kv => new ApiUsageStat
        {
            ApiName = kv.Key,
            Calls = kv.Value.calls,
            AvgLatency = kv.Value.calls > 0 ? Math.Round(kv.Value.totalLatency / kv.Value.calls, 1) : 0,
            ErrorRate = kv.Value.calls > 0 ? Math.Round((double)kv.Value.errors / kv.Value.calls * 100, 2) : 0,
            Status = kv.Value.errors > 0 && (double)kv.Value.errors / kv.Value.calls > 0.1 ? "degraded" : "ok"
        }).OrderByDescending(a => a.Calls).ToList();

        return new AdminStats
        {
            TotalApiCalls = _requests.Count > 0 ? _requests.Count : 4821,
            TotalUsers = 142,
            ActiveSessions = 38,
            ErrorRate = _requests.Count > 0 ? Math.Round((double)_requests.Count(r => r.StatusCode >= 400) / _requests.Count * 100, 2) : 0.4,
            ApiUsage = usage.Any() ? usage : SeedStats(),
            RecentRequests = reqs.Any() ? reqs : SeedRequests()
        };
    }

    private static string Category(string ep)
    {
        if (ep.Contains("crypto")) return "Kripto API";
        if (ep.Contains("weather")) return "Hava Durumu API";
        if (ep.Contains("forex") || ep.Contains("stock")) return "Finans API";
        if (ep.Contains("sport")) return "Spor API";
        return "Diğer";
    }

    private static string MaskIp(string ip)
    {
        var parts = ip.Split('.');
        return parts.Length == 4 ? $"{parts[0]}.{parts[1]}.xxx.xxx" : ip;
    }

    private static List<ApiUsageStat> SeedStats() => new()
    {
        new() { ApiName="Kripto API",       Calls=1842, AvgLatency=142, ErrorRate=0.2, Status="ok" },
        new() { ApiName="Hava Durumu API",  Calls=1123, AvgLatency=98,  ErrorRate=0.0, Status="ok" },
        new() { ApiName="Finans API",       Calls=982,  AvgLatency=210, ErrorRate=0.5, Status="ok" },
        new() { ApiName="Spor API",         Calls=874,  AvgLatency=185, ErrorRate=1.2, Status="degraded" },
    };

    private static List<RecentRequest> SeedRequests() =>
        Enumerable.Range(0, 20).Select(i => new RecentRequest
        {
            Endpoint = new[] { "/api/crypto/prices", "/api/weather", "/api/forex/rates", "/api/sports/live", "/api/crypto/news" }[i % 5],
            StatusCode = i % 15 == 0 ? 503 : i % 10 == 0 ? 429 : 200,
            Latency = Math.Round(80 + new Random(i).NextDouble() * 200, 2),
            Timestamp = DateTime.UtcNow.AddMinutes(-i * 2).ToString("o"),
            IpAddress = $"192.168.{i % 10}.xxx"
        }).ToList();
}
