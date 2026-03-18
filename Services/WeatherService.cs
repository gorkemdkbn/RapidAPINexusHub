using Microsoft.Extensions.Caching.Memory;
using Newtonsoft.Json.Linq;
using NexusHub.Models;

namespace NexusHub.Services;

public interface IWeatherService
{
    Task<WeatherData?> GetWeatherAsync(string city);
    Task<WeatherData?> GetWeatherByCoordinatesAsync(double lat, double lon);
}

public class WeatherService : IWeatherService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly IMemoryCache _cache;

    private const string Host = "open-weather13.p.rapidapi.com";

    public WeatherService(HttpClient http, IConfiguration config, IMemoryCache cache)
    {
        _http = http;
        _config = config;
        _cache = cache;
    }

    private void SetHeaders()
    {
        if (!_http.DefaultRequestHeaders.Contains("X-RapidAPI-Key"))
            _http.DefaultRequestHeaders.Add("X-RapidAPI-Key", _config["RapidApi:Key"]);

        if (!_http.DefaultRequestHeaders.Contains("X-RapidAPI-Host"))
            _http.DefaultRequestHeaders.Add("X-RapidAPI-Host", Host);
    }

    public async Task<WeatherData?> GetWeatherAsync(string city)
    {
        var cacheKey = $"weather_{city.ToLower()}";

        if (_cache.TryGetValue(cacheKey, out WeatherData? cached))
            return cached;

        try
        {
            SetHeaders();

            var currentUrl = $"https://{Host}/city/{Uri.EscapeDataString(city)}";

            var currentResponse = await _http.GetAsync(currentUrl);

            if (!currentResponse.IsSuccessStatusCode)
                return MockWeather(city);

            var currentJson = JObject.Parse(await currentResponse.Content.ReadAsStringAsync());

            var lat = currentJson["coord"]?["lat"]?.Value<double>() ?? 0;
            var lon = currentJson["coord"]?["lon"]?.Value<double>() ?? 0;

            JObject? forecastJson = null;

            if (lat != 0 && lon != 0)
            {
                var forecastUrl =
                    $"https://{Host}/fivedaysforecast?latitude={lat}&longitude={lon}&lang=EN";

                var forecastResponse = await _http.GetAsync(forecastUrl);

                if (forecastResponse.IsSuccessStatusCode)
                {
                    forecastJson = JObject.Parse(await forecastResponse.Content.ReadAsStringAsync());
                }
            }

            var result = ParseCurrent(currentJson, forecastJson);

            _cache.Set(cacheKey, result,
                TimeSpan.FromMinutes(_config.GetValue<int>("Cache:WeatherTtlMinutes", 10)));

            return result;
        }
        catch
        {
            return MockWeather(city);
        }
    }

    public async Task<WeatherData?> GetWeatherByCoordinatesAsync(double lat, double lon)
    {
        var cacheKey = $"weather_{lat:F2}_{lon:F2}";

        if (_cache.TryGetValue(cacheKey, out WeatherData? cached))
            return cached;

        try
        {
            SetHeaders();

            var currentUrl = $"https://{Host}/latlon/{lat}/{lon}";

            var currentResponse = await _http.GetAsync(currentUrl);

            if (!currentResponse.IsSuccessStatusCode)
                return MockWeather("Konum");

            var currentJson = JObject.Parse(await currentResponse.Content.ReadAsStringAsync());

            JObject? forecastJson = null;

            var forecastUrl =
                $"https://{Host}/fivedaysforecast?latitude={lat}&longitude={lon}&lang=EN";

            var forecastResponse = await _http.GetAsync(forecastUrl);

            if (forecastResponse.IsSuccessStatusCode)
            {
                forecastJson = JObject.Parse(await forecastResponse.Content.ReadAsStringAsync());
            }

            var result = ParseCurrent(currentJson, forecastJson);

            _cache.Set(cacheKey, result,
                TimeSpan.FromMinutes(_config.GetValue<int>("Cache:WeatherTtlMinutes", 10)));

            return result;
        }
        catch
        {
            return MockWeather("Konum");
        }
    }

    private WeatherData ParseCurrent(JObject j, JObject? forecast)
    {
        double KtoC(double k) => Math.Round(k - 273.15, 1);

        var main = j["main"];
        var wind = j["wind"];
        var weather = j["weather"]?[0];

        var result = new WeatherData
        {
            City = j["name"]?.ToString() ?? "",
            Country = j["sys"]?["country"]?.ToString() ?? "",
            Temperature = KtoC(main?["temp"]?.Value<double>() ?? 273),
            FeelsLike = KtoC(main?["feels_like"]?.Value<double>() ?? 273),
            Humidity = main?["humidity"]?.Value<int>() ?? 0,
            WindSpeed = wind?["speed"]?.Value<double>() ?? 0,
            TempMin = KtoC(main?["temp_min"]?.Value<double>() ?? 273),
            TempMax = KtoC(main?["temp_max"]?.Value<double>() ?? 273),
            Description = weather?["description"]?.ToString() ?? "",
            Icon = $"https://openweathermap.org/img/wn/{weather?["icon"]?.ToString() ?? "01d"}@2x.png",
        };

        if (forecast?["list"] is JArray list && list.Count > 0)
        {
            result.Hourly = list.Take(8).Select(item => new HourlyForecast
            {
                Time = DateTimeOffset.FromUnixTimeSeconds(item["dt"]?.Value<long>() ?? 0)
                    .LocalDateTime.ToString("HH:mm"),
                Temp = KtoC(item["main"]?["temp"]?.Value<double>() ?? 273),
                Icon = WeatherEmoji(item["weather"]?[0]?["icon"]?.ToString() ?? "01d")
            }).ToList();

            result.Daily = list
                .GroupBy(item => DateTimeOffset.FromUnixTimeSeconds(item["dt"]?.Value<long>() ?? 0)
                    .LocalDateTime.Date)
                .Take(7)
                .Select((g, i) => new DailyForecast
                {
                    Day = i == 0 ? "Bugün" : i == 1 ? "Yarın" : g.Key.ToString("ddd"),
                    TempMin = KtoC(g.Min(x => x["main"]?["temp_min"]?.Value<double>() ?? 273)),
                    TempMax = KtoC(g.Max(x => x["main"]?["temp_max"]?.Value<double>() ?? 273)),
                    Icon = WeatherEmoji(g.First()["weather"]?[0]?["icon"]?.ToString() ?? "01d"),
                    Description = g.First()["weather"]?[0]?["description"]?.ToString() ?? ""
                }).ToList();
        }
        else
        {
            result.Hourly = MockHourly();
            result.Daily = MockDaily();
        }

        return result;
    }

    private static string WeatherEmoji(string icon) => icon[..2] switch
    {
        "01" => "☀️",
        "02" => "🌤️",
        "03" => "⛅",
        "04" => "☁️",
        "09" => "🌧️",
        "10" => "🌦️",
        "11" => "⛈️",
        "13" => "❄️",
        "50" => "🌫️",
        _ => "🌤️"
    };

    private static List<HourlyForecast> MockHourly()
    {
        var rng = new Random();
        return Enumerable.Range(0, 8).Select(i => new HourlyForecast
        {
            Time = DateTime.Now.AddHours(i * 3).ToString("HH:mm"),
            Temp = Math.Round(18.0 + rng.NextDouble() * 6 - 3, 1),
            Icon = "🌤️"
        }).ToList();
    }

    private static List<DailyForecast> MockDaily()
    {
        var days = new[] { "Bugün", "Yarın", "Çar", "Per", "Cum", "Cmt", "Paz" };
        var icons = new[] { "☀️", "🌤️", "⛅", "🌧️", "⛈️", "🌤️", "☀️" };
        var rng = new Random();

        return days.Select((d, i) => new DailyForecast
        {
            Day = d,
            TempMin = Math.Round(10.0 + rng.NextDouble() * 5, 1),
            TempMax = Math.Round(22.0 + rng.NextDouble() * 8, 1),
            Icon = icons[i],
            Description = "Parçalı bulutlu"
        }).ToList();
    }

    private static WeatherData MockWeather(string city) => new()
    {
        City = city,
        Country = "TR",
        Temperature = 18.5,
        FeelsLike = 17.2,
        Humidity = 65,
        WindSpeed = 3.2,
        Description = "Parçalı bulutlu",
        Icon = "https://openweathermap.org/img/wn/02d@2x.png",
        TempMin = 14.0,
        TempMax = 23.0,
        Hourly = MockHourly(),
        Daily = MockDaily()
    };
}