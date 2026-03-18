using Microsoft.AspNetCore.Mvc;
using NexusHub.Models;
using NexusHub.Services;
using System.Diagnostics;

namespace NexusHub.Controllers;

public class CryptoController : Controller
{
    private readonly ICryptoService _crypto;
    private readonly IAdminService _admin;

    public CryptoController(ICryptoService crypto, IAdminService admin)
    {
        _crypto = crypto;
        _admin = admin;
    }

    // GET /Crypto  →  MVC View
    public async Task<IActionResult> Index(int limit = 30)
    {
        var sw = Stopwatch.StartNew();

        var t1 = _crypto.GetTopCryptosAsync(limit);
        var t2 = _crypto.GetCryptoNewsAsync(9);
        await Task.WhenAll(t1, t2);

        var vm = new CryptoViewModel
        {
            Prices = t1.Result,
            News   = t2.Result
        };

        sw.Stop();
        _admin.TrackRequest("/Crypto/Index", 200, sw.Elapsed.TotalMilliseconds,
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

        return View(vm);
    }

    // ── API endpoints ──────────────────────────────────────

    [HttpGet("/api/crypto/prices")]
    public async Task<IActionResult> GetPrices([FromQuery] int limit = 20)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var data = await _crypto.GetTopCryptosAsync(limit);
            sw.Stop();
            _admin.TrackRequest("/api/crypto/prices", 200, sw.Elapsed.TotalMilliseconds,
                HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");
            return Ok(new ApiResponse<List<CryptoPrice>> { Success = true, Data = data });
        }
        catch (Exception ex)
        {
            return Ok(new ApiResponse<List<CryptoPrice>> { Success = false, Error = ex.Message });
        }
    }

    [HttpGet("/api/crypto/price/{symbol}")]
    public async Task<IActionResult> GetPrice(string symbol)
    {
        var data = await _crypto.GetCryptoPriceAsync(symbol);
        return Ok(new ApiResponse<CryptoPrice> { Success = data != null, Data = data });
    }

    [HttpGet("/api/crypto/news")]
    public async Task<IActionResult> GetNews([FromQuery] int limit = 12)
    {
        var data = await _crypto.GetCryptoNewsAsync(limit);
        return Ok(new ApiResponse<List<CryptoNews>> { Success = true, Data = data });
    }
}
