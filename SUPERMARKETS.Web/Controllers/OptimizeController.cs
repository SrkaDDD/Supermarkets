using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Web.Models.Dto;
using SUPERMARKETS.Web.Services;

namespace SUPERMARKETS.Web.Controllers;

public class OptimizeController : Controller
{
    private readonly ApiClient _api;
    public OptimizeController(ApiClient api) => _api = api;

    private void SetLayout() => ViewData["Layout"] = "_ConsumerLayout";

    // GET /optimize
    [HttpGet]
    public IActionResult Index()
    {
        SetLayout();
        ViewData["ActiveNav"] = "optimize";
        ViewData["Title"] = "Optimizacija kupovine";
        return View();
    }

    // POST /optimize/run
    [HttpPost]
    public async Task<IActionResult> Run([FromBody] OptimizeRequest req)
    {
        if (req.Items == null || req.Items.Count == 0)
            return BadRequest("Lista je prazna.");

        var items = req.Items.Select(i => new OptimizeItemRequest
        {
            ProductId = i.ProductId,
            Quantity = i.Quantity,
            Name = i.Name
        }).ToList();

        var result = await _api.OptimizeAsync(items, req.Lat, req.Lon, req.RadiusKm ?? 10);

        if (result == null)
            return StatusCode(500, "Optimizacija nije uspjela.");

        return Json(result);
    }

    // GET /optimize/search?q=mlijeko
    [HttpGet]
    public async Task<IActionResult> Search(string q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
            return Json(new List<object>());

        var items = await _api.FridgeSearchAsync(q);
        return Json(items ?? new());
    }

    // POST /optimize/alternatives
    [HttpPost]
    public async Task<IActionResult> Alternatives([FromBody] List<int> productIds)
    {
        if (productIds == null || productIds.Count == 0)
            return Json(new Dictionary<int, object>());

        var result = await _api.GetAlternativesAsync(productIds);
        return Json(result ?? new());
    }

    public class OptimizeRequest
    {
        public List<OptimizeRequestItem> Items { get; set; } = new();
        public double? Lat { get; set; }
        public double? Lon { get; set; }
        public double? RadiusKm { get; set; }
    }

    public class OptimizeRequestItem
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public string? Name { get; set; }
    }
}
