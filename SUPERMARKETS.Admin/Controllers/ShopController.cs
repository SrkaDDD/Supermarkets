using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Admin.Services;

namespace SUPERMARKETS.Admin.Controllers;

public class ShopController : Controller
{
    private readonly ApiClient _api;
    public ShopController(ApiClient api) => _api = api;

    private void SetLayout() => ViewData["Layout"] = "_ConsumerLayout";

    // GET /shop  or  /shop?q=mlijeko&categoryId=5&page=2
    [HttpGet]
    public async Task<IActionResult> Index(string? q, int? categoryId, int page = 1, int pageSize = 24)
    {
        SetLayout();
        ViewData["ActiveNav"] = "shop";
        ViewData["SearchQuery"] = q;

        var categories = await _api.GetCategoriesAsync();
        ViewBag.Categories = categories ?? new();
        ViewBag.SelectedCategory = categoryId;
        ViewBag.Q = q;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;

        var products = string.IsNullOrWhiteSpace(q)
            ? await _api.GetProductsAsync(page, pageSize, categoryId)
            : await _api.SearchProductsAsync(q, page, pageSize);

        return View(products);
    }

    // GET /shop/discounts?page=2
    [HttpGet]
    public async Task<IActionResult> Discounts(int page = 1, int pageSize = 24)
    {
        SetLayout();
        ViewData["ActiveNav"] = "shop";
        ViewData["Title"] = "Akcije i popusti";

        var products = await _api.GetDiscountsAsync(page, pageSize);
        ViewBag.Page = page;
        return View(products);
    }
}
