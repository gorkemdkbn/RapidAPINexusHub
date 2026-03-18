using Microsoft.AspNetCore.Mvc;
using NexusHub.Models;
using NexusHub.Services;
using System.Diagnostics;

namespace NexusHub.Controllers;

public class SportsController : Controller
{
    private readonly ISportsService _sports;
    private readonly IAdminService _admin;

    public SportsController(ISportsService sports, IAdminService admin)
    {
        _sports = sports;
        _admin = admin;
    }

    // GET /Sports  →  MVC View
    public async Task<IActionResult> Index()
    {
        var sw = Stopwatch.StartNew();

        var t1 = _sports.GetLiveMatchesAsync();
        var t2 = _sports.GetTodayMatchesAsync();
        var t3 = _sports.GetSportNewsAsync(9);
        await Task.WhenAll(t1, t2, t3);

        var vm = new SportsViewModel
        {
            LiveMatches  = t1.Result,
            TodayMatches = t2.Result,
            News         = t3.Result
        };

        sw.Stop();
        _admin.TrackRequest("/Sports/Index", 200, sw.Elapsed.TotalMilliseconds,
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

        return View(vm);
    }

    // ── API endpoints ──────────────────────────────────────

    [HttpGet("/api/sports/live")]
    public async Task<IActionResult> GetLive()
    {
        var data = await _sports.GetLiveMatchesAsync();
        return Ok(new ApiResponse<List<SportMatch>> { Success = true, Data = data });
    }

    [HttpGet("/api/sports/today")]
    public async Task<IActionResult> GetToday()
    {
        var data = await _sports.GetTodayMatchesAsync();
        return Ok(new ApiResponse<List<SportMatch>> { Success = true, Data = data });
    }

    [HttpGet("/api/sports/news")]
    public async Task<IActionResult> GetNews([FromQuery] int limit = 12)
    {
        var data = await _sports.GetSportNewsAsync(limit);
        return Ok(new ApiResponse<List<SportNews>> { Success = true, Data = data });
    }
}
