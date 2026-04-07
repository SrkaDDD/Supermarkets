using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Admin.Services;

namespace SUPERMARKETS.Admin.Controllers;

[Authorize]
public class ReceiptsController : Controller
{
    private readonly ApiClient _api;
    public ReceiptsController(ApiClient api) => _api = api;

    private void SetLayout() => ViewData["Layout"] = "_ConsumerLayout";

    // GET /receipts
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        SetLayout();
        ViewData["Title"] = "Istorija računa";

        var receipts = await _api.GetReceiptsAsync();
        return View(receipts ?? new());
    }

    // GET /receipts/detail/ABC123
    [HttpGet]
    public async Task<IActionResult> Detail(string iic)
    {
        SetLayout();
        ViewData["Title"] = "Detalji računa";

        var items = await _api.GetReceiptItemsAsync(iic);
        ViewBag.Iic = iic;
        return View(items ?? new());
    }
}
