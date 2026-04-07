using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;
using System.Security.Claims;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/usercart")]
    [Authorize]
    public class UserCartController : ControllerBase
    {
        private readonly SupermarketsContext _db;

        public UserCartController(SupermarketsContext db)
        {
            _db = db;
        }

        private string CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? throw new UnauthorizedAccessException();

        // GET api/usercart
        [HttpGet]
        public async Task<IActionResult> GetCart()
        {
            var items = await _db.UserCartItems
                .Where(x => x.UserId == CurrentUserId)
                .OrderBy(x => x.UpdatedAt)
                .Select(x => new
                {
                    x.ProductId,
                    x.ProductName,
                    x.Quantity,
                    x.NaMjeru,
                    x.UpdatedAt,
                    Price = _db.ProductSellerPriceHistories
                        .Where(p => p.ProductId == x.ProductId)
                        .Min(p => (decimal?)p.Price)
                })
                .ToListAsync();

            return Ok(items);
        }

        // PUT api/usercart
        [HttpPut]
        public async Task<IActionResult> UpsertItem([FromBody] UpsertCartItemDto dto)
        {
            if (dto.ProductId <= 0 || dto.Quantity <= 0)
                return BadRequest();

            var userId = CurrentUserId;
            var existing = await _db.UserCartItems
                .FirstOrDefaultAsync(x => x.UserId == userId && x.ProductId == dto.ProductId);

            if (existing != null)
            {
                existing.Quantity = dto.Quantity;
                existing.NaMjeru = dto.NaMjeru;
                existing.ProductName = dto.ProductName;
                existing.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                _db.UserCartItems.Add(new UserCartItem
                {
                    UserId = userId,
                    ProductId = dto.ProductId,
                    ProductName = dto.ProductName,
                    Quantity = dto.Quantity,
                    NaMjeru = dto.NaMjeru,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
            return Ok();
        }

        // DELETE api/usercart/{productId}
        [HttpDelete("{productId:int}")]
        public async Task<IActionResult> RemoveItem(int productId)
        {
            var userId = CurrentUserId;
            var item = await _db.UserCartItems
                .FirstOrDefaultAsync(x => x.UserId == userId && x.ProductId == productId);

            if (item != null)
            {
                _db.UserCartItems.Remove(item);
                await _db.SaveChangesAsync();
            }

            return Ok();
        }

        // DELETE api/usercart
        [HttpDelete]
        public async Task<IActionResult> ClearCart()
        {
            var userId = CurrentUserId;
            var items = await _db.UserCartItems
                .Where(x => x.UserId == userId)
                .ToListAsync();

            _db.UserCartItems.RemoveRange(items);
            await _db.SaveChangesAsync();
            return Ok();
        }
    }

    public class UpsertCartItemDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public decimal Quantity { get; set; }
        public bool NaMjeru { get; set; }
    }
}
