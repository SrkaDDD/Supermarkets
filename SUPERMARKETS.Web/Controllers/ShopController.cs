using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Web.Services;

namespace SUPERMARKETS.Web.Controllers;

public class ShopController : Controller
{
    private readonly ApiClient _api;
    public ShopController(ApiClient api) => _api = api;

    private void SetLayout() => ViewData["Layout"] = "_ConsumerLayout";

    // GET /shop  or  /shop?q=mlijeko&categoryId=5&page=2
    [HttpGet]
    public async Task<IActionResult> Index(string? q, int? categoryId, int? minDiscount, int? maxDiscount, int page = 1, int pageSize = 24)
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
        ViewBag.MinDiscount = minDiscount;
        ViewBag.MaxDiscount = maxDiscount;

        var products = string.IsNullOrWhiteSpace(q)
            ? await _api.GetProductsAsync(page, pageSize, categoryId, minDiscount: minDiscount, maxDiscount: maxDiscount)
            : await _api.SearchProductsAsync(q, page, pageSize);

        // Age verification
        if (User.Identity?.IsAuthenticated == true)
        {
            var profile = await _api.GetProfileAsync();
            ViewBag.IsAdult = profile?.IsAdult ?? false;
        }
        else
        {
            ViewBag.IsAdult = false;
        }

        return View(products);
    }

    // GET /shop/categories — JSON za sidebar
    [HttpGet]
    public async Task<IActionResult> Categories()
    {
        var categories = await _api.GetCategoriesAsync();
        return Json(categories ?? new());
    }

    // GET /shop/product/5
    [HttpGet]
    public async Task<IActionResult> Product(int id)
    {
        SetLayout();
        var product = await _api.GetProductAsync(id);
        if (product == null)
            return RedirectToAction("Index");

        ViewData["Title"] = product.DisplayName;
        return View(product);
    }

    // GET /shop/more?q=&categoryId=&page=2&pageSize=24  — returns partial HTML for infinite scroll
    [HttpGet]
    public async Task<IActionResult> More(string? q, int? categoryId, int? minDiscount, int? maxDiscount, int page = 2, int pageSize = 24)
    {
        var products = string.IsNullOrWhiteSpace(q)
            ? await _api.GetProductsAsync(page, pageSize, categoryId, minDiscount: minDiscount, maxDiscount: maxDiscount)
            : await _api.SearchProductsAsync(q, page, pageSize);
        if (products == null || !products.Items.Any())
            return Content("");
        return PartialView("_ProductCards", products.Items);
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
