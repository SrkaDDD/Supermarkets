using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Web.Services;

namespace SUPERMARKETS.Web.Controllers;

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
        ViewData["ActiveNav"] = "chef";
        ViewData["Title"] = "Lični kuvar";

        var status = await _api.GetRecipeStatusAsync();
        ViewBag.Points = status?.Points ?? 0;
        ViewBag.CanGenerate = status?.CanGenerate ?? false;

        return View();
    }

    // GET /chef/fridgecount  — fridge item count + names for the current user
    [HttpGet]
    public async Task<IActionResult> FridgeCount()
    {
        var items = await _api.GetFridgeAsync();
        var names = items?
            .Select(i => i.Name)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Distinct()
            .OrderBy(n => n)
            .ToList() ?? new();
        return Json(new { count = items?.Count ?? 0, names });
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

    // GET /chef/meal/{id}  — get recipe from DB
    [HttpGet]
    public async Task<IActionResult> Meal(int id)
    {
        var meal = await _api.GetMealAsync(id);
        if (meal == null) return NotFound();
        return Json(meal);
    }

    // POST /chef/save
    [HttpPost]
    public async Task<IActionResult> Save([FromBody] SaveRequest req)
    {
        var ok = await _api.SaveRecipeAsync(req.RecipeName ?? "", req.RecipeText ?? "");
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

    // POST /chef/deductpoints
    [HttpPost]
    public async Task<IActionResult> DeductPoints([FromBody] DeductRequest req)
    {
        var ok = await _api.DeductPointsAsync(req.Amount, "chef_recipe_view");
        return ok ? Ok() : BadRequest("Nema dovoljno poena.");
    }

    public class CuisineRequest { public string? MealType { get; set; } }
    public class SuggestRequest { public string? MealType { get; set; } public string? Cuisine { get; set; } public string? Dietary { get; set; } }
    public class SaveRequest { public string? RecipeName { get; set; } public string? RecipeText { get; set; } }
    public class DeductRequest { public int Amount { get; set; } }
}
