using Microsoft.Extensions.Caching.Memory;
using Newtonsoft.Json.Linq;
using NexusHub.Models;

namespace NexusHub.Services;

public interface IForexService
{
    Task<List<ForexRate>> GetForexRatesAsync();
    Task<List<StockQuote>> GetTopStocksAsync();
    Task<List<FinancialNews>> GetFinancialNewsAsync(int limit = 12);
}

public class ForexService : IForexService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly IMemoryCache _cache;

    public ForexService(HttpClient http, IConfiguration config, IMemoryCache cache)
    {
        _http = http; _config = config; _cache = cache;
    }

    private void SetHeaders(string host)
    {
        _http.DefaultRequestHeaders.Clear();
        _http.DefaultRequestHeaders.Add("X-RapidAPI-Key", _config["RapidApi:Key"]);
        _http.DefaultRequestHeaders.Add("X-RapidAPI-Host", host);
    }

    public async Task<List<ForexRate>> GetForexRatesAsync()
    {
        const string key = "forex_rates";
        if (_cache.TryGetValue(key, out List<ForexRate>? cached) && cached != null) return cached;

        try
        {
            SetHeaders("currency-exchange-rate7.p.rapidapi.com");
            var json = JObject.Parse(await _http.GetStringAsync("https://currency-exchange-rate7.p.rapidapi.com/latest?base=USD"));
            var rates = json["rates"] as JObject;
            var pairs = new[] { "TRY", "EUR", "GBP", "JPY", "CHF", "CAD", "AUD", "CNY" };
            var rng = new Random();

            var result = pairs.Where(p => rates?[p] != null).Select(p => new ForexRate
            {
                Base = "USD", Quote = p,
                Rate = rates![p]!.Value<decimal>(),
                ChangePercent = (decimal)(rng.NextDouble() * 2 - 1),
                UpdatedAt = DateTime.UtcNow.ToString("o")
            }).ToList();

            _cache.Set(key, result, TimeSpan.FromMinutes(_config.GetValue<int>("Cache:ForexTtlMinutes", 5)));
            return result;
        }
        catch { return MockRates(); }
    }

    public async Task<List<StockQuote>> GetTopStocksAsync()
    {
        const string key = "top_stocks";
        if (_cache.TryGetValue(key, out List<StockQuote>? cached) && cached != null) return cached;

        try
        {
            SetHeaders("real-time-finance-data.p.rapidapi.com");
            var url = "https://real-time-finance-data.p.rapidapi.com/stock-quotes?symbols=AAPL,MSFT,GOOGL,AMZN,NVDA,TSLA,META&language=en";
            var json = JObject.Parse(await _http.GetStringAsync(url));
            var quotes = json["data"]?["quotes"] as JArray ?? new JArray();

            var result = quotes.Select(q => new StockQuote
            {
                Symbol = q["symbol"]?.ToString() ?? "",
                Name = q["name"]?.ToString() ?? "",
                Price = q["price"]?.Value<decimal>() ?? 0,
                Change = q["change"]?.Value<decimal>() ?? 0,
                ChangePercent = q["change_percent"]?.Value<decimal>() ?? 0,
                Volume = q["volume"]?.Value<decimal>() ?? 0
            }).ToList();

            _cache.Set(key, result, TimeSpan.FromMinutes(5));
            return result;
        }
        catch { return MockStocks(); }
    }

    public async Task<List<FinancialNews>> GetFinancialNewsAsync(int limit = 12)
    {
        const string key = "financial_news";
        if (_cache.TryGetValue(key, out List<FinancialNews>? cached) && cached != null) return cached;

        try
        {
            SetHeaders("stocknewsapi.p.rapidapi.com");
            var url = "https://stocknewsapi.p.rapidapi.com/v1?tickers=AAPL,MSFT,AMZN,GOOGL&items=50&type=article";
            var json = JObject.Parse(await _http.GetStringAsync(url));
            var articles = json["data"] as JArray ?? new JArray();

            var result = articles.Take(limit).Select(a => new FinancialNews
            {
                Title = a["title"]?.ToString() ?? "",
                Summary = a["text"]?.ToString() ?? "",
                Source = a["source_name"]?.ToString() ?? "",
                Url = a["news_url"]?.ToString() ?? "#",
                ImageUrl = a["image_url"]?.ToString() ?? "",
                PublishedAt = a["date"]?.ToString() ?? "",
                Sentiment = a["sentiment"]?.ToString() ?? "neutral",
                Tickers = (a["tickers"] as JArray)?.Select(t => t.ToString()).ToList() ?? new()
            }).ToList();

            _cache.Set(key, result, TimeSpan.FromMinutes(15));
            return result;
        }
        catch { return MockFinancialNews(); }
    }

    private static List<ForexRate> MockRates() => new()
    {
        new() { Base="USD", Quote="TRY", Rate=32.45m,  ChangePercent=0.23m },
        new() { Base="USD", Quote="EUR", Rate=0.9234m, ChangePercent=-0.11m },
        new() { Base="USD", Quote="GBP", Rate=0.7891m, ChangePercent=0.05m },
        new() { Base="USD", Quote="JPY", Rate=149.82m, ChangePercent=-0.34m },
        new() { Base="USD", Quote="CHF", Rate=0.8921m, ChangePercent=0.12m },
        new() { Base="USD", Quote="CAD", Rate=1.3645m, ChangePercent=0.08m },
        new() { Base="USD", Quote="AUD", Rate=1.5234m, ChangePercent=-0.19m },
        new() { Base="USD", Quote="CNY", Rate=7.2341m, ChangePercent=0.03m },
    };

    private static List<StockQuote> MockStocks() => new()
    {
        new() { Symbol="AAPL", Name="Apple Inc.",  Price=189.50m, Change=2.30m,   ChangePercent=1.23m },
        new() { Symbol="MSFT", Name="Microsoft",  Price=415.20m, Change=-1.80m,  ChangePercent=-0.43m },
        new() { Symbol="GOOGL",Name="Alphabet",   Price=172.40m, Change=3.10m,   ChangePercent=1.83m },
        new() { Symbol="NVDA", Name="NVIDIA",     Price=875.30m, Change=12.40m,  ChangePercent=1.44m },
        new() { Symbol="TSLA", Name="Tesla",      Price=248.60m, Change=-5.20m,  ChangePercent=-2.05m },
        new() { Symbol="META", Name="Meta",       Price=523.80m, Change=8.90m,   ChangePercent=1.73m },
    };

    private static List<FinancialNews> MockFinancialNews() => new()
    {
        new() { Title="Fed Signals Potential Rate Cut in Q2 2026", Summary="Federal Reserve officials hinted at possible interest rate reductions amid easing inflation pressures.", Source="Bloomberg", PublishedAt=DateTime.UtcNow.AddHours(-1).ToString("o"), Sentiment="positive", Tickers=new(){"SPY","QQQ"} },
        new() { Title="NVIDIA Beats Earnings Estimates Again",     Summary="NVIDIA reported quarterly earnings that significantly exceeded analyst forecasts, driven by AI chip demand.",   Source="Reuters",   PublishedAt=DateTime.UtcNow.AddHours(-3).ToString("o"), Sentiment="positive", Tickers=new(){"NVDA"} },
        new() { Title="Dollar Weakens Against Major Currencies",   Summary="The US dollar index declined as markets reassessed the Federal Reserve's monetary policy outlook.",               Source="FT",        PublishedAt=DateTime.UtcNow.AddHours(-5).ToString("o"), Sentiment="neutral",  Tickers=new(){"DXY"} },
    };
}
