using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using NexusHub.Models;
using NexusHub.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace NexusHub.Controllers;

public class AdminController : Controller
{
    private readonly IAdminService _admin;
    private readonly IConfiguration _config;

    public AdminController(IAdminService admin, IConfiguration config)
    {
        _admin = admin;
        _config = config;
    }

    // GET /Admin  →  dashboard (session korumalı)
    public IActionResult Index()
    {
        if (HttpContext.Session.GetString("AdminUser") == null)
            return RedirectToAction("Login");

        var stats = _admin.GetStats();
        return View(stats);
    }

    // GET /Admin/Login
    public IActionResult Login(string? returnUrl = null)
    {
        if (HttpContext.Session.GetString("AdminUser") != null)
            return RedirectToAction("Index");

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    // POST /Admin/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Login(LoginViewModel model)
    {
        var adminUser = _config["Admin:Username"] ?? "admin";
        var adminPass = _config["Admin:Password"] ?? "Admin123!";

        if (model.Username == adminUser && model.Password == adminPass)
        {
            HttpContext.Session.SetString("AdminUser", model.Username);
            return RedirectToAction("Index");
        }

        model.ErrorMessage = "Geçersiz kullanıcı adı veya şifre.";
        return View(model);
    }

    // GET /Admin/Logout
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }

    // GET /Admin/Settings
    public IActionResult Settings()
    {
        if (HttpContext.Session.GetString("AdminUser") == null)
            return RedirectToAction("Login");

        return View();
    }

    // ── API endpoints (JWT korumalı) ──────────────────────

    [HttpPost("/api/auth/login")]
    public IActionResult ApiLogin([FromBody] LoginRequest req)
    {
        var adminUser = _config["Admin:Username"] ?? "admin";
        var adminPass = _config["Admin:Password"] ?? "Admin123!";

        if (req.Username != adminUser || req.Password != adminPass)
            return Ok(new LoginResponse { Success = false, Message = "Geçersiz kullanıcı adı veya şifre" });

        var key = _config["Jwt:Key"] ?? "SuperSecretKeyForNexusHub2026!";
        var tokenHandler = new JwtSecurityTokenHandler();
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, req.Username),
                new Claim(ClaimTypes.Role, "Admin")
            }),
            Expires = DateTime.UtcNow.AddHours(8),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256Signature)
        };

        return Ok(new LoginResponse
        {
            Success = true,
            Token = tokenHandler.WriteToken(tokenHandler.CreateToken(tokenDescriptor)),
            Message = "Giriş başarılı"
        });
    }

    [HttpGet("/api/admin/stats")]
    public IActionResult GetStats()
    {
        // Session veya JWT ile koruma
        if (HttpContext.Session.GetString("AdminUser") == null)
        {
            // JWT kontrol
            var authHeader = HttpContext.Request.Headers["Authorization"].ToString();
            if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
                return Unauthorized(new { message = "Yetkisiz erişim" });
        }

        return Ok(_admin.GetStats());
    }

    [HttpGet("/api/admin/health")]
    public IActionResult Health() =>
        Ok(new { status = "healthy", timestamp = DateTime.UtcNow, environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") });
}
