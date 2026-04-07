using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Admin.Services;

namespace SUPERMARKETS.Admin.Controllers;

[Authorize]
public class FamilyController : Controller
{
    private readonly ApiClient _api;
    public FamilyController(ApiClient api) => _api = api;

    private void SetLayout() => ViewData["Layout"] = "_ConsumerLayout";

    // GET /family
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        SetLayout();
        ViewData["Title"] = "Moja porodica";

        var family = await _api.GetMyFamilyAsync();
        return View(family); // null = no family yet
    }

    // POST /family/create
    [HttpPost]
    public async Task<IActionResult> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest();

        var family = await _api.CreateFamilyAsync(name);
        if (family == null) return StatusCode(500, "Kreiranje nije uspjelo.");
        return Json(family);
    }

    // POST /family/join
    [HttpPost]
    public async Task<IActionResult> Join(string inviteCode)
    {
        if (string.IsNullOrWhiteSpace(inviteCode))
            return BadRequest();

        var family = await _api.JoinFamilyAsync(inviteCode.Trim());
        if (family == null) return BadRequest("Pogrešan pozivni kod.");
        return Json(family);
    }

    // POST /family/leave
    [HttpPost]
    public async Task<IActionResult> Leave()
    {
        var ok = await _api.LeaveFamilyAsync();
        return ok ? Ok() : StatusCode(500);
    }

    // POST /family/disband
    [HttpPost]
    public async Task<IActionResult> Disband()
    {
        var ok = await _api.DisbandFamilyAsync();
        return ok ? Ok() : StatusCode(500);
    }

    // POST /family/kick
    [HttpPost]
    public async Task<IActionResult> Kick(string userId)
    {
        var ok = await _api.KickMemberAsync(userId);
        return ok ? Ok() : StatusCode(500);
    }

    // POST /family/refresh-code
    [HttpPost]
    public async Task<IActionResult> RefreshCode()
    {
        var code = await _api.RefreshInviteCodeAsync();
        if (code == null) return StatusCode(500);
        return Json(new { code });
    }

    // POST /family/nickname
    [HttpPost]
    public async Task<IActionResult> Nickname(string nickname)
    {
        var ok = await _api.SetNicknameAsync(nickname);
        return ok ? Ok() : StatusCode(500);
    }

    // ─── CART ─────────────────────────────────────────────────────────────────

    // GET /family/cart
    [HttpGet]
    public async Task<IActionResult> Cart()
    {
        SetLayout();
        ViewData["Title"] = "Zajednička korpa";

        // Check if user has family
        var family = await _api.GetMyFamilyAsync();
        if (family == null)
            return RedirectToAction("Index");

        var cart = await _api.GetFamilyCartAsync();
        ViewBag.Family = family;
        return View(cart ?? new());
    }

    // POST /family/cart/add
    [HttpPost]
    public async Task<IActionResult> CartAdd(int productId, int quantity = 1)
    {
        var ok = await _api.AddToFamilyCartAsync(productId, quantity);
        return ok ? Ok() : StatusCode(500);
    }

    // DELETE /family/cart/remove/5
    [HttpDelete]
    public async Task<IActionResult> CartRemove(int id)
    {
        var ok = await _api.RemoveFamilyCartItemAsync(id);
        return ok ? Ok() : StatusCode(500);
    }

    // PUT /family/cart/qty/5
    [HttpPut]
    public async Task<IActionResult> CartQty(int id, int qty)
    {
        var ok = await _api.UpdateFamilyCartQtyAsync(id, qty);
        return ok ? Ok() : StatusCode(500);
    }

    // POST /family/cart/optimize
    [HttpPost]
    public async Task<IActionResult> CartOptimize([FromBody] CartOptimizeRequest req)
    {
        var result = await _api.OptimizeFamilyCartAsync(req.Lat, req.Lon, req.RadiusKm ?? 10);
        if (result == null) return StatusCode(500);
        return Json(result);
    }

    // DELETE /family/cart/clear-mine
    [HttpDelete]
    public async Task<IActionResult> CartClearMine()
    {
        var ok = await _api.ClearMyFamilyCartItemsAsync();
        return ok ? Ok() : StatusCode(500);
    }

    public class CartOptimizeRequest
    {
        public double? Lat { get; set; }
        public double? Lon { get; set; }
        public double? RadiusKm { get; set; }
    }
}
