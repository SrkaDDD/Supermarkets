using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Web.Services;

namespace SUPERMARKETS.Web.Controllers;

public class SettingsController : Controller
{
    private readonly ApiClient _api;
    public SettingsController(ApiClient api) => _api = api;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewData["Layout"] = "_ConsumerLayout";
        ViewData["ActiveNav"] = "settings";
        ViewData["Title"] = "Podešavanja";

        if (User.Identity?.IsAuthenticated == true)
        {
            ViewBag.Points = await _api.GetPointsAsync();
            ViewBag.Family = await _api.GetMyFamilyAsync();
        }

        return View();
    }
}
