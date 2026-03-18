using Microsoft.AspNetCore.Mvc;
using NexusHub.Models;
using NexusHub.Services;
using System.Diagnostics;

namespace NexusHub.Controllers;

public class HomeController : Controller
{
    private readonly ICryptoService _crypto;
    private readonly IWeatherService _weather;
    private readonly IForexService _forex;
    private readonly ISportsService _sports;
    private readonly IAdminService _admin;

    public HomeController(ICryptoService crypto, IWeatherService weather,
        IForexService forex, ISportsService sports, IAdminService admin)
    {
        _crypto = crypto;
        _weather = weather;
        _forex = forex;
        _sports = sports;
        _admin = admin;
    }

    public async Task<IActionResult> Index(string city = "Istanbul")
    {
        var sw = Stopwatch.StartNew();

        var t1 = _crypto.GetTopCryptosAsync(6);
        var t2 = _weather.GetWeatherAsync(city);
        var t3 = _forex.GetForexRatesAsync();
        var t4 = _sports.GetLiveMatchesAsync();
        var t5 = _crypto.GetCryptoNewsAsync(6);
        await Task.WhenAll(t1, t2, t3, t4, t5);

        var vm = new DashboardViewModel
        {
            TopCryptos  = t1.Result,
            Weather     = t2.Result,
            ForexRates  = t3.Result,
            LiveMatches = t4.Result,
            LatestNews  = t5.Result
        };

        sw.Stop();
        _admin.TrackRequest("/Home/Index", 200, sw.Elapsed.TotalMilliseconds,
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

        return View(vm);
    }

    public IActionResult Error()
    {
        return View();
    }
}
