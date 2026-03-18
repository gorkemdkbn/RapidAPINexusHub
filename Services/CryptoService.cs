using Microsoft.Extensions.Caching.Memory;
using Newtonsoft.Json.Linq;
using NexusHub.Models;

namespace NexusHub.Services;

public interface ICryptoService
{
    Task<List<CryptoPrice>> GetTopCryptosAsync(int limit = 20);
    Task<List<CryptoNews>> GetCryptoNewsAsync(int limit = 12);
    Task<CryptoPrice?> GetCryptoPriceAsync(string symbol);
}

public class CryptoService : ICryptoService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly IMemoryCache _cache;

    public CryptoService(HttpClient http, IConfiguration config, IMemoryCache cache)
    {
        _http = http;
        _config = config;
        _cache = cache;
    }

    private void SetHeaders(string host)
    {
        _http.DefaultRequestHeaders.Clear();
        _http.DefaultRequestHeaders.Add("X-RapidAPI-Key", _config["RapidApi:Key"]);
        _http.DefaultRequestHeaders.Add("X-RapidAPI-Host", host);
    }

    public async Task<List<CryptoPrice>> GetTopCryptosAsync(int limit = 20)
    {
        var key = $"crypto_prices_{limit}";
        if (_cache.TryGetValue(key, out List<CryptoPrice>? cached) && cached != null) return cached;

        try
        {
            SetHeaders("coingecko.p.rapidapi.com");
            var url = $"https://coingecko.p.rapidapi.com/coins/markets?vs_currency=usd&order=market_cap_desc&per_page={limit}&page=1&sparkline=false";
            var json = JArray.Parse(await _http.GetStringAsync(url));

            var result = json.Select(c => new CryptoPrice
            {
                Symbol = c["symbol"]?.ToString()?.ToUpper() ?? "",
                Name = c["name"]?.ToString() ?? "",
                Price = c["current_price"]?.Value<decimal>() ?? 0,
                Change24h = c["price_change_24h"]?.Value<decimal>() ?? 0,
                ChangePercent24h = c["price_change_percentage_24h"]?.Value<decimal>() ?? 0,
                MarketCap = c["market_cap"]?.Value<decimal>() ?? 0,
                Volume24h = c["total_volume"]?.Value<decimal>() ?? 0,
                ImageUrl = c["image"]?.ToString() ?? ""
            }).ToList();

            _cache.Set(key, result, TimeSpan.FromMinutes(_config.GetValue<int>("Cache:CryptoTtlMinutes", 2)));
            return result;
        }
        catch { return MockPrices(); }
    }

    public async Task<List<CryptoNews>> GetCryptoNewsAsync(int limit = 12)
    {
        const string key = "crypto_news";
        if (_cache.TryGetValue(key, out List<CryptoNews>? cached) && cached != null) return cached;

        try
        {
            SetHeaders("cryptocurrency-news2.p.rapidapi.com");
            var json = JObject.Parse(await _http.GetStringAsync("https://cryptocurrency-news2.p.rapidapi.com/v1/coindesk"));
            var articles = json["data"] as JArray ?? new JArray();

            var result = articles.Take(limit).Select(a => new CryptoNews
            {
                Title = a["title"]?.ToString() ?? "",
                Summary = a["description"]?.ToString() ?? "",
                Source = a["source"]?.ToString() ?? "CoinDesk",
                Url = a["url"]?.ToString() ?? "#",
                ImageUrl = a["thumbnail"]?.ToString() ?? "",
                PublishedAt = a["createdAt"]?.ToString() ?? "",
                Sentiment = "neutral"
            }).ToList();

            _cache.Set(key, result, TimeSpan.FromMinutes(_config.GetValue<int>("Cache:NewsTtlMinutes", 15)));
            return result;
        }
        catch { return MockNews(); }
    }

    public async Task<CryptoPrice?> GetCryptoPriceAsync(string symbol)
    {
        var all = await GetTopCryptosAsync(100);
        return all.FirstOrDefault(c => c.Symbol.ToLower() == symbol.ToLower());
    }

    private static List<CryptoPrice> MockPrices() => new()
    {
        new() { Symbol="BTC", Name="Bitcoin",  Price=67420.50m, ChangePercent24h=2.34m,  MarketCap=1320000000000m, Volume24h=28000000000m, ImageUrl="https://assets.coingecko.com/coins/images/1/small/bitcoin.png" },
        new() { Symbol="ETH", Name="Ethereum", Price=3521.80m,  ChangePercent24h=-1.12m, MarketCap=423000000000m,  Volume24h=14000000000m, ImageUrl="https://assets.coingecko.com/coins/images/279/small/ethereum.png" },
        new() { Symbol="BNB", Name="BNB",      Price=412.30m,   ChangePercent24h=0.87m,  MarketCap=61000000000m,  Volume24h=1800000000m,  ImageUrl="https://assets.coingecko.com/coins/images/825/small/bnb-icon2_2x.png" },
        new() { Symbol="SOL", Name="Solana",   Price=178.90m,   ChangePercent24h=3.45m,  MarketCap=82000000000m,  Volume24h=3200000000m,  ImageUrl="https://assets.coingecko.com/coins/images/4128/small/solana.png" },
        new() { Symbol="XRP", Name="XRP",      Price=0.6234m,   ChangePercent24h=-0.54m, MarketCap=35000000000m,  Volume24h=1200000000m,  ImageUrl="https://assets.coingecko.com/coins/images/44/small/xrp-symbol-white-128.png" },
        new() { Symbol="ADA", Name="Cardano",  Price=0.4821m,   ChangePercent24h=1.23m,  MarketCap=17000000000m,  Volume24h=450000000m,   ImageUrl="https://assets.coingecko.com/coins/images/975/small/cardano.png" },
    };

    private static List<CryptoNews> MockNews() => new()
    {
        new() { Title="Bitcoin Reaches New Monthly High Amid ETF Inflows", Summary="Bitcoin surged past key resistance levels as institutional demand through ETFs continues to grow.", Source="CoinDesk", PublishedAt=DateTime.UtcNow.AddHours(-2).ToString("o"), Sentiment="positive" },
        new() { Title="Ethereum Upgrade: What Developers Need to Know", Summary="The upcoming Ethereum network upgrade introduces improvements to gas efficiency and smart contract execution.", Source="CoinTelegraph", PublishedAt=DateTime.UtcNow.AddHours(-4).ToString("o"), Sentiment="positive" },
        new() { Title="Crypto Market Sees Mixed Signals on Regulatory Front", Summary="Global regulators continue to debate cryptocurrency frameworks while the market remains cautiously optimistic.", Source="Decrypt", PublishedAt=DateTime.UtcNow.AddHours(-6).ToString("o"), Sentiment="neutral" },
    };
}
