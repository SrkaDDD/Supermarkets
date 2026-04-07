using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Web.Services;

namespace SUPERMARKETS.Web.Controllers;

public class CartItemRequest
{
    public int ProductId { get; set; }
    public string? ProductName { get; set; }
    public decimal Quantity { get; set; }
    public bool NaMjeru { get; set; }
}

public class ListController : Controller
{
    private readonly ApiClient _api;
    public ListController(ApiClient api) => _api = api;

    private void SetLayout() => ViewData["Layout"] = "_ConsumerLayout";

    // GET /list
    [HttpGet]
    public IActionResult Index()
    {
        SetLayout();
        ViewData["ActiveNav"] = "list";
        ViewData["Title"] = "Moja lista";
        return View();
    }

    // GET /list/cart — AJAX: returns user cart via server-side API call (avoids JWT expiry in browser)
    [HttpGet]
    public async Task<IActionResult> Cart()
    {
        if (User.Identity?.IsAuthenticated != true)
            return Json(new { notAuthenticated = true });

        var items = await _api.GetUserCartAsync();
        return Json(items ?? new());
    }

    // PUT /list/cartitem — AJAX: upsert cart item via server-side API call
    [HttpPut]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CartItem([FromBody] CartItemRequest req)
    {
        if (User.Identity?.IsAuthenticated != true)
            return Unauthorized();

        var ok = await _api.UpsertUserCartItemAsync(req.ProductId, req.ProductName ?? "", req.Quantity, req.NaMjeru);
        return ok ? Ok() : StatusCode(500);
    }

    // DELETE /list/cartitem/{id} — AJAX: delete cart item via server-side API call
    [HttpDelete]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CartItem(int id)
    {
        if (User.Identity?.IsAuthenticated != true)
            return Unauthorized();

        var ok = await _api.DeleteUserCartItemAsync(id);
        return ok ? Ok() : StatusCode(500);
    }

    // GET /list/family — AJAX: returns family cart items as JSON
    [HttpGet]
    public async Task<IActionResult> Family()
    {
        if (!User.Identity?.IsAuthenticated == true)
            return Json(new { notAuthenticated = true });

        var family = await _api.GetMyFamilyAsync();
        if (family == null)
            return Json(new { noFamily = true });

        var cart = await _api.GetFamilyCartAsync();
        return Json(new
        {
            familyName = family.Name,
            items = cart ?? new()
        });
    }
}
