using Microsoft.Extensions.Caching.Memory;
using Newtonsoft.Json.Linq;
using NexusHub.Models;

namespace NexusHub.Services;

public interface ISportsService
{
    Task<List<SportMatch>> GetLiveMatchesAsync();
    Task<List<SportMatch>> GetTodayMatchesAsync();
    Task<List<SportNews>> GetSportNewsAsync(int limit = 12);
}

public class SportsService : ISportsService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly IMemoryCache _cache;

    public SportsService(HttpClient http, IConfiguration config, IMemoryCache cache)
    {
        _http = http; _config = config; _cache = cache;
    }

    private void SetHeaders()
    {
        _http.DefaultRequestHeaders.Clear();
        _http.DefaultRequestHeaders.Add("X-RapidAPI-Key", _config["RapidApi:Key"]);
        _http.DefaultRequestHeaders.Add("X-RapidAPI-Host", "api-football-v1.p.rapidapi.com");
    }

    public async Task<List<SportMatch>> GetLiveMatchesAsync()
    {
        const string key = "live_matches";
        if (_cache.TryGetValue(key, out List<SportMatch>? cached) && cached != null) return cached;

        try
        {
            SetHeaders();
            var json = JObject.Parse(await _http.GetStringAsync("https://api-football-v1.p.rapidapi.com/v3/fixtures?live=all"));
            var fixtures = json["response"] as JArray ?? new JArray();
            var result = fixtures.Take(20).Select(f => ParseFixture(f, "LIVE")).ToList();
            _cache.Set(key, result, TimeSpan.FromMinutes(_config.GetValue<int>("Cache:SportsTtlMinutes", 3)));
            return result;
        }
        catch { return MockMatches("LIVE"); }
    }

    public async Task<List<SportMatch>> GetTodayMatchesAsync()
    {
        const string key = "today_matches";
        if (_cache.TryGetValue(key, out List<SportMatch>? cached) && cached != null) return cached;

        try
        {
            SetHeaders();
            var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            var json = JObject.Parse(await _http.GetStringAsync($"https://api-football-v1.p.rapidapi.com/v3/fixtures?date={today}"));
            var fixtures = json["response"] as JArray ?? new JArray();
            var result = fixtures.Take(30).Select(f => ParseFixture(f, "")).ToList();
            _cache.Set(key, result, TimeSpan.FromMinutes(3));
            return result;
        }
        catch { return MockMatches(""); }
    }

    public async Task<List<SportNews>> GetSportNewsAsync(int limit = 12)
    {
        const string key = "sport_news";
        if (_cache.TryGetValue(key, out List<SportNews>? cached) && cached != null) return cached;
        var result = MockSportNews().Take(limit).ToList();
        _cache.Set(key, result, TimeSpan.FromMinutes(15));
        return await Task.FromResult(result);
    }

    private static SportMatch ParseFixture(JToken f, string forceStatus)
    {
        var fixture = f["fixture"]; var teams = f["teams"];
        var goals = f["goals"]; var league = f["league"];
        return new SportMatch
        {
            Id = fixture?["id"]?.ToString() ?? "",
            League = league?["name"]?.ToString() ?? "",
            LeagueLogo = league?["logo"]?.ToString() ?? "",
            HomeTeam = teams?["home"]?["name"]?.ToString() ?? "",
            AwayTeam = teams?["away"]?["name"]?.ToString() ?? "",
            HomeLogo = teams?["home"]?["logo"]?.ToString() ?? "",
            AwayLogo = teams?["away"]?["logo"]?.ToString() ?? "",
            HomeScore = goals?["home"]?.ToString() ?? "-",
            AwayScore = goals?["away"]?.ToString() ?? "-",
            Status = forceStatus.Length > 0 ? forceStatus : fixture?["status"]?["short"]?.ToString() ?? "",
            Minute = fixture?["status"]?["elapsed"]?.ToString() ?? "",
            Date = fixture?["date"]?.ToString() ?? ""
        };
    }

    private static List<SportMatch> MockMatches(string status) => new()
    {
        new() { Id="1", League="Süper Lig",              HomeTeam="Galatasaray",     AwayTeam="Fenerbahçe",    HomeScore="2", AwayScore="1", Status=status.Length>0?status:"LIVE", Minute="67" },
        new() { Id="2", League="Premier League",          HomeTeam="Manchester City", AwayTeam="Arsenal",       HomeScore="1", AwayScore="1", Status=status.Length>0?status:"LIVE", Minute="54" },
        new() { Id="3", League="La Liga",                 HomeTeam="Real Madrid",     AwayTeam="Barcelona",     HomeScore="3", AwayScore="2", Status="FT" },
        new() { Id="4", League="Serie A",                 HomeTeam="Inter Milan",     AwayTeam="Juventus",      HomeScore="-", AwayScore="-", Status="NS" },
        new() { Id="5", League="Bundesliga",              HomeTeam="Bayern Munich",   AwayTeam="Dortmund",      HomeScore="2", AwayScore="0", Status="FT" },
        new() { Id="6", League="UEFA Champions League",   HomeTeam="PSG",             AwayTeam="Bayern Munich", HomeScore="1", AwayScore="2", Status="FT" },
    };

    private static List<SportNews> MockSportNews() => new()
    {
        new() { Title="Galatasaray Şampiyonlar Ligi'nde Tarihi Gece",   Summary="Galatasaray, Şampiyonlar Ligi'nde harika bir performans sergileyerek grubu lider tamamladı.", Source="NTV Spor", PublishedAt=DateTime.UtcNow.AddHours(-1).ToString("o"), Sport="Futbol" },
        new() { Title="Fenerbahçe Transfer Bombası Patladı",            Summary="Fenerbahçe'nin dünyaca ünlü yıldızı kadrosuna kattığı açıklandı.",                             Source="Fanatik",  PublishedAt=DateTime.UtcNow.AddHours(-3).ToString("o"), Sport="Futbol" },
        new() { Title="NBA: Lakers vs. Celtics Maç Özeti",              Summary="Los Angeles Lakers, Boston Celtics'i overtime'da yenerek serisini uzattı.",                    Source="ESPN",     PublishedAt=DateTime.UtcNow.AddHours(-5).ToString("o"), Sport="Basketbol" },
        new() { Title="Formula 1: Yeni Sezon Takvimi Açıklandı",       Summary="FIA, 2026 Formula 1 sezonunun yarış takvimini resmen açıkladı. 24 yarış planlanıyor.",          Source="F1.com",   PublishedAt=DateTime.UtcNow.AddHours(-8).ToString("o"), Sport="F1" },
    };
}
