using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FavoriteController : ControllerBase
    {
        private readonly SupermarketsContext _db;

        public FavoriteController(SupermarketsContext db) => _db = db;

        private bool IsGoogleUser() =>
            User.FindFirst("auth_provider")?.Value == "google";

        private int? GetAccountId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(claim, out int id)) return id;
            return null;
        }

        private string? GetGoogleUserId() =>
            IsGoogleUser() ? User.FindFirst(ClaimTypes.NameIdentifier)?.Value : null;

        private IQueryable<UserFavorite> MyFavorites() =>
            IsGoogleUser()
                ? _db.UserFavorites.Where(f => f.GoogleUserId == GetGoogleUserId())
                : _db.UserFavorites.Where(f => f.AccountId == GetAccountId());

        // GET /api/favorite/ids  — lista product ID-ova za trenutnog korisnika
        [HttpGet("ids")]
        public async Task<IActionResult> GetIds()
        {
            var ids = await MyFavorites().Select(f => f.ProductId).ToListAsync();
            return Ok(ids);
        }

        // GET /api/favorite  — puni produkti sa cijenama
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var productIds = await MyFavorites().Select(f => f.ProductId).ToListAsync();

            var products = await _db.Products
                .Where(p => productIds.Contains(p.Id))
                .Include(p => p.ProductName)
                .Include(p => p.ProductPhotos)
                .Include(p => p.ProductSellerPriceHistories)
                .ThenInclude(h => h.Seller)
                .ToListAsync();

            var result = products.Select(p =>
            {
                var photo = p.ProductPhotos?.OrderBy(ph => ph.Id).FirstOrDefault();
                var prices = p.ProductSellerPriceHistories?
                    .GroupBy(h => h.SellerId)
                    .Select(g => {
                        var latest = g.OrderByDescending(h => h.TimeOfInsert).First();
                        return new
                        {
                            sellerId = latest.SellerId,
                            sellerName = latest.Seller?.Name,
                            price = latest.Price,
                            regularPrice = latest.RegularPrice,
                            hasDiscount = latest.RegularPrice.HasValue && latest.RegularPrice > latest.Price
                        };
                    })
                    .OrderBy(x => x.price)
                    .ToList();

                var lowest = prices?.FirstOrDefault();
                return new
                {
                    id = p.Id,
                    name = p.ProductName?.DisplayName,
                    photo = photo?.Name,
                    price = lowest?.price,
                    sellerName = lowest?.sellerName,
                    regularPrice = lowest?.regularPrice,
                    hasDiscount = p.LowestDiscountPercent.HasValue && p.LowestDiscountPercent > 0,
                    lowestDiscountPercent = p.LowestDiscountPercent,
                    naMjeru = p.NaMjeru ?? false,
                    prices = prices
                };
            });

            return Ok(result);
        }

        // POST /api/favorite/{productId}  — toggle (dodaj ili ukloni)
        [HttpPost("{productId:int}")]
        public async Task<IActionResult> Toggle(int productId)
        {
            UserFavorite? existing;
            if (IsGoogleUser())
            {
                var gid = GetGoogleUserId();
                existing = await _db.UserFavorites
                    .FirstOrDefaultAsync(f => f.GoogleUserId == gid && f.ProductId == productId);
            }
            else
            {
                var aid = GetAccountId();
                existing = await _db.UserFavorites
                    .FirstOrDefaultAsync(f => f.AccountId == aid && f.ProductId == productId);
            }

            if (existing != null)
            {
                _db.UserFavorites.Remove(existing);
                await _db.SaveChangesAsync();
                return Ok(new { isFavorite = false });
            }

            var fav = new UserFavorite { ProductId = productId };
            if (IsGoogleUser()) fav.GoogleUserId = GetGoogleUserId();
            else fav.AccountId = GetAccountId();

            _db.UserFavorites.Add(fav);
            await _db.SaveChangesAsync();
            return Ok(new { isFavorite = true });
        }
    }
}
