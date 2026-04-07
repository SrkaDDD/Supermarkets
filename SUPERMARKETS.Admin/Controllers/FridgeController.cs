using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Admin.Services;

namespace SUPERMARKETS.Admin.Controllers;

[Authorize]
public class FridgeController : Controller
{
    private readonly ApiClient _api;
    public FridgeController(ApiClient api) => _api = api;

    private void SetLayout() => ViewData["Layout"] = "_ConsumerLayout";

    // GET /fridge
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        SetLayout();
        ViewData["ActiveNav"] = "fridge";
        ViewData["Title"] = "Moj frižider";

        var items = await _api.GetFridgeAsync();
        return View(items ?? new());
    }

    // GET /fridge/pantry
    [HttpGet]
    public async Task<IActionResult> Pantry()
    {
        SetLayout();
        ViewData["Title"] = "Moja ostava";

        var items = await _api.GetPantryAsync();
        return View(items ?? new());
    }

    // POST /fridge/pantry
    [HttpPost]
    public async Task<IActionResult> SavePantry([FromBody] List<string> checkedItems)
    {
        var ok = await _api.SavePantryAsync(checkedItems ?? new());
        return ok ? Ok() : StatusCode(500);
    }

    // POST /fridge/add — add product by ID
    [HttpPost]
    public async Task<IActionResult> Add(int productId, decimal quantity = 1)
    {
        var ok = await _api.AddFridgeByProductIdAsync(productId, quantity);
        return ok ? Ok() : StatusCode(500);
    }

    // POST /fridge/add-custom
    [HttpPost]
    public async Task<IActionResult> AddCustom([FromBody] AddCustomRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest();

        var ok = await _api.AddCustomFridgeItemAsync(req.Name, req.Quantity, req.Unit);
        return ok ? Ok() : StatusCode(500);
    }

    // DELETE /fridge/remove/5
    [HttpDelete]
    public async Task<IActionResult> Remove(int id)
    {
        var ok = await _api.RemoveFromFridgeAsync(id);
        return ok ? Ok() : StatusCode(500);
    }

    // PATCH /fridge/quantity/5
    [HttpPatch]
    public async Task<IActionResult> Quantity(int id, [FromBody] decimal quantity)
    {
        var ok = await _api.UpdateFridgeQuantityAsync(id, quantity);
        return ok ? Ok() : StatusCode(500);
    }

    // DELETE /fridge/clear
    [HttpDelete]
    public async Task<IActionResult> Clear()
    {
        var ok = await _api.ClearFridgeAsync();
        return ok ? Ok() : StatusCode(500);
    }

    // GET /fridge/search?q=...
    [HttpGet]
    public async Task<IActionResult> Search(string q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
            return Json(new List<object>());

        var items = await _api.FridgeSearchAsync(q);
        return Json(items ?? new());
    }

    public class AddCustomRequest
    {
        public string? Name { get; set; }
        public decimal Quantity { get; set; } = 1;
        public string? Unit { get; set; }
    }
}
