using Microsoft.AspNetCore.Mvc;
using NexusHub.Models;
using NexusHub.Services;
using System.Diagnostics;

namespace NexusHub.Controllers;

public class ForexController : Controller
{
    private readonly IForexService _forex;
    private readonly IAdminService _admin;

    public ForexController(IForexService forex, IAdminService admin)
    {
        _forex = forex;
        _admin = admin;
    }

    // GET /Forex  →  MVC View
    public async Task<IActionResult> Index()
    {
        var sw = Stopwatch.StartNew();

        var t1 = _forex.GetForexRatesAsync();
        var t2 = _forex.GetTopStocksAsync();
        var t3 = _forex.GetFinancialNewsAsync(9);
        await Task.WhenAll(t1, t2, t3);

        var vm = new ForexViewModel
        {
            Rates  = t1.Result,
            Stocks = t2.Result,
            News   = t3.Result
        };

        sw.Stop();
        _admin.TrackRequest("/Forex/Index", 200, sw.Elapsed.TotalMilliseconds,
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

        return View(vm);
    }

    // ── API endpoints ──────────────────────────────────────

    [HttpGet("/api/forex/rates")]
    public async Task<IActionResult> GetRates()
    {
        var data = await _forex.GetForexRatesAsync();
        return Ok(new ApiResponse<List<ForexRate>> { Success = true, Data = data });
    }

    [HttpGet("/api/forex/stocks")]
    public async Task<IActionResult> GetStocks()
    {
        var data = await _forex.GetTopStocksAsync();
        return Ok(new ApiResponse<List<StockQuote>> { Success = true, Data = data });
    }

    [HttpGet("/api/forex/news")]
    public async Task<IActionResult> GetNews([FromQuery] int limit = 12)
    {
        var data = await _forex.GetFinancialNewsAsync(limit);
        return Ok(new ApiResponse<List<FinancialNews>> { Success = true, Data = data });
    }
}
