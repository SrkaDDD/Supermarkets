using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Admin.Models.Dto;
using SUPERMARKETS.Admin.Services;

namespace SUPERMARKETS.Admin.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly ApiClient _api;
    public ProfileController(ApiClient api) => _api = api;

    private void SetLayout() => ViewData["Layout"] = "_ConsumerLayout";

    // GET /profile
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        SetLayout();
        ViewData["ActiveNav"] = "profile";
        ViewData["Title"] = "Moj profil";

        var profile = await _api.GetProfileAsync();
        return View(profile);
    }

    // POST /profile
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(UserProfileDto model)
    {
        SetLayout();
        ViewData["Title"] = "Moj profil";

        var ok = await _api.UpdateProfileAsync(model);
        TempData[ok ? "Success" : "Error"] = ok ? "Profil je sačuvan." : "Greška pri čuvanju.";
        return RedirectToAction("Index");
    }

    // GET /profile/health
    [HttpGet]
    public async Task<IActionResult> Health()
    {
        SetLayout();
        ViewData["Title"] = "Zdravstveni profil";

        var health = await _api.GetHealthAsync();
        return View(health ?? new HealthProfileDto());
    }

    // POST /profile/health
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Health(HealthProfileDto model)
    {
        SetLayout();
        var ok = await _api.UpdateHealthAsync(model);
        TempData[ok ? "Success" : "Error"] = ok ? "Zdravstveni profil je sačuvan." : "Greška.";
        return RedirectToAction("Health");
    }

    // GET /profile/points
    [HttpGet]
    public async Task<IActionResult> Points()
    {
        SetLayout();
        ViewData["ActiveNav"] = "profile";
        ViewData["Title"] = "Poeni i nagrade";

        var points = await _api.GetPointsAsync();
        return View(points);
    }
}
