using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Web.Services;

namespace SUPERMARKETS.Web.Controllers;

[Authorize]
public class FavoritesController : Controller
{
    private readonly ApiClient _api;
    public FavoritesController(ApiClient api) => _api = api;

    private void SetLayout() => ViewData["Layout"] = "_ConsumerLayout";

    // GET /favorites
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        SetLayout();
        ViewData["Title"] = "Omiljeni proizvodi";
        ViewData["ActiveNav"] = "favorites";

        var products = await _api.GetFavoritesAsync();
        return View(products ?? new());
    }

    // POST /favorites/toggle/{productId}  — AJAX
    [HttpPost]
    public async Task<IActionResult> Toggle(int productId)
    {
        var result = await _api.ToggleFavoriteAsync(productId);
        if (result == null) return StatusCode(500);
        return Json(new { isFavorite = result.Value });
    }

    // GET /favorites/ids  — AJAX: lista ID-ova za označavanje srca na kartici
    [HttpGet]
    public async Task<IActionResult> Ids()
    {
        var ids = await _api.GetFavoriteIdsAsync();
        return Json(ids ?? new());
    }

    // GET /favorites/banner  — AJAX: mini podaci za baner (id, displayName, photoUrl)
    [HttpGet]
    public async Task<IActionResult> Banner()
    {
        var products = await _api.GetFavoritesAsync();
        if (products == null || !products.Any()) return Json(new object[0]);
        var result = products.Select(p => new { p.Id, p.DisplayName, p.PhotoUrl });
        return Json(result);
    }
}
