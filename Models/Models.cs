namespace NexusHub.Models;

// ─── CRYPTO ───────────────────────────────────────────────
public class CryptoPrice
{
    public string Symbol { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Change24h { get; set; }
    public decimal ChangePercent24h { get; set; }
    public decimal MarketCap { get; set; }
    public decimal Volume24h { get; set; }
    public string ImageUrl { get; set; } = "";
}

public class CryptoNews
{
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Source { get; set; } = "";
    public string Url { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string PublishedAt { get; set; } = "";
    public string Sentiment { get; set; } = "neutral";
}

public class CryptoViewModel
{
    public List<CryptoPrice> Prices { get; set; } = new();
    public List<CryptoNews> News { get; set; } = new();
}

// ─── WEATHER ──────────────────────────────────────────────
public class WeatherData
{
    public string City { get; set; } = "";
    public string Country { get; set; } = "";
    public double Temperature { get; set; }
    public double FeelsLike { get; set; }
    public int Humidity { get; set; }
    public double WindSpeed { get; set; }
    public string Description { get; set; } = "";
    public string Icon { get; set; } = "";
    public double TempMin { get; set; }
    public double TempMax { get; set; }
    public List<HourlyForecast> Hourly { get; set; } = new();
    public List<DailyForecast> Daily { get; set; } = new();
}

public class HourlyForecast
{
    public string Time { get; set; } = "";
    public double Temp { get; set; }
    public string Icon { get; set; } = "";
}

public class DailyForecast
{
    public string Day { get; set; } = "";
    public double TempMin { get; set; }
    public double TempMax { get; set; }
    public string Icon { get; set; } = "";
    public string Description { get; set; } = "";
}

// ─── FOREX ────────────────────────────────────────────────
public class ForexRate
{
    public string Base { get; set; } = "";
    public string Quote { get; set; } = "";
    public decimal Rate { get; set; }
    public decimal Change { get; set; }
    public decimal ChangePercent { get; set; }
    public string UpdatedAt { get; set; } = "";
}

public class StockQuote
{
    public string Symbol { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Change { get; set; }
    public decimal ChangePercent { get; set; }
    public decimal Volume { get; set; }
    public decimal MarketCap { get; set; }
}

public class FinancialNews
{
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Source { get; set; } = "";
    public string Url { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string PublishedAt { get; set; } = "";
    public string Sentiment { get; set; } = "neutral";
    public List<string> Tickers { get; set; } = new();
}

public class ForexViewModel
{
    public List<ForexRate> Rates { get; set; } = new();
    public List<StockQuote> Stocks { get; set; } = new();
    public List<FinancialNews> News { get; set; } = new();
}

// ─── SPORTS ───────────────────────────────────────────────
public class SportMatch
{
    public string Id { get; set; } = "";
    public string League { get; set; } = "";
    public string LeagueLogo { get; set; } = "";
    public string HomeTeam { get; set; } = "";
    public string AwayTeam { get; set; } = "";
    public string HomeScore { get; set; } = "-";
    public string AwayScore { get; set; } = "-";
    public string Status { get; set; } = "";
    public string Date { get; set; } = "";
    public string HomeLogo { get; set; } = "";
    public string AwayLogo { get; set; } = "";
    public string Minute { get; set; } = "";
}

public class SportNews
{
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Source { get; set; } = "";
    public string Url { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string PublishedAt { get; set; } = "";
    public string Sport { get; set; } = "";
}

public class SportsViewModel
{
    public List<SportMatch> LiveMatches { get; set; } = new();
    public List<SportMatch> TodayMatches { get; set; } = new();
    public List<SportNews> News { get; set; } = new();
}

// ─── ADMIN ────────────────────────────────────────────────
public class AdminStats
{
    public int TotalApiCalls { get; set; }
    public int TotalUsers { get; set; }
    public int ActiveSessions { get; set; }
    public double ErrorRate { get; set; }
    public List<ApiUsageStat> ApiUsage { get; set; } = new();
    public List<RecentRequest> RecentRequests { get; set; } = new();
}

public class ApiUsageStat
{
    public string ApiName { get; set; } = "";
    public int Calls { get; set; }
    public double AvgLatency { get; set; }
    public double ErrorRate { get; set; }
    public string Status { get; set; } = "ok";
}

public class RecentRequest
{
    public string Endpoint { get; set; } = "";
    public int StatusCode { get; set; }
    public double Latency { get; set; }
    public string Timestamp { get; set; } = "";
    public string IpAddress { get; set; } = "";
}

public class LoginViewModel
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string? ErrorMessage { get; set; }
    public string? ReturnUrl { get; set; }
}

// ─── HOME / DASHBOARD ─────────────────────────────────────
public class DashboardViewModel
{
    public List<CryptoPrice> TopCryptos { get; set; } = new();
    public WeatherData? Weather { get; set; }
    public List<ForexRate> ForexRates { get; set; } = new();
    public List<SportMatch> LiveMatches { get; set; } = new();
    public List<CryptoNews> LatestNews { get; set; } = new();
}

// ─── API RESPONSE ─────────────────────────────────────────
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Error { get; set; }
    public string CachedAt { get; set; } = DateTime.UtcNow.ToString("o");
}

// ─── AUTH ─────────────────────────────────────────────────
public class LoginRequest
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}

public class LoginResponse
{
    public bool Success { get; set; }
    public string Token { get; set; } = "";
    public string Message { get; set; } = "";
}
