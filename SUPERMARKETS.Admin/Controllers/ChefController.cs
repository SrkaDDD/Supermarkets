using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Admin.Services;

namespace SUPERMARKETS.Admin.Controllers;

[Authorize]
public class ChefController : Controller
{
    private readonly ApiClient _api;
    public ChefController(ApiClient api) => _api = api;

    private void SetLayout() => ViewData["Layout"] = "_ConsumerLayout";

    // GET /chef
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        SetLayout();
        ViewData["Title"] = "Lični kuvar";

        var status = await _api.GetRecipeStatusAsync();
        ViewBag.Points = status?.Points ?? 0;
        ViewBag.CanGenerate = status?.CanGenerate ?? false;

        return View();
    }

    // POST /chef/cuisines  — get available cuisines for meal type
    [HttpPost]
    public async Task<IActionResult> Cuisines([FromBody] CuisineRequest req)
    {
        var result = await _api.GetCuisineAvailabilityAsync(req.MealType ?? "lunch");
        return Json(result?.Cuisines ?? new());
    }

    // POST /chef/suggest  — get meal suggestions
    [HttpPost]
    public async Task<IActionResult> Suggest([FromBody] SuggestRequest req)
    {
        var suggestions = await _api.SuggestMealsAsync(
            req.MealType ?? "lunch",
            req.Cuisine,
            req.Dietary);

        return Json(suggestions ?? new());
    }

    // POST /chef/generate  — generate full recipe
    [HttpPost]
    public async Task<IActionResult> Generate([FromBody] GenerateRequest req)
    {
        var recipe = await _api.StreamRecipeAsync(
            req.MealType ?? "lunch",
            req.Suggestion ?? "",
            req.Cuisine,
            req.Dietary,
            req.AddOn);

        if (recipe == null)
            return StatusCode(500, "Generisanje nije uspjelo.");

        return Content(recipe, "text/plain");
    }

    // POST /chef/save
    [HttpPost]
    public async Task<IActionResult> Save([FromBody] SaveRequest req)
    {
        var ok = await _api.SaveRecipeAsync(req.RecipeJson ?? "", req.Filter);
        return ok ? Ok() : StatusCode(500);
    }

    // GET /chef/saved
    [HttpGet]
    public async Task<IActionResult> Saved()
    {
        SetLayout();
        ViewData["Title"] = "Sačuvani recepti";

        var recipes = await _api.GetSavedRecipesAsync();
        return View(recipes ?? new());
    }

    public class CuisineRequest { public string? MealType { get; set; } }
    public class SuggestRequest { public string? MealType { get; set; } public string? Cuisine { get; set; } public string? Dietary { get; set; } }
    public class GenerateRequest { public string? MealType { get; set; } public string? Suggestion { get; set; } public string? Cuisine { get; set; } public string? Dietary { get; set; } public string? AddOn { get; set; } }
    public class SaveRequest { public string? RecipeJson { get; set; } public string? Filter { get; set; } }
}
