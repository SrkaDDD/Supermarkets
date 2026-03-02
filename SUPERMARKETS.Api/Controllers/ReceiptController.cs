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
    public class ReceiptController : ControllerBase
    {
        private readonly SupermarketsContext _db;

        public ReceiptController(SupermarketsContext db)
        {
            _db = db;
        }

        // POST api/receipt/submit
        // Mobilna app šalje QR url koji je skenirala
        [HttpPost("submit")]
        public async Task<IActionResult> SubmitReceipt([FromBody] SubmitReceiptDto request)
        {
            if (string.IsNullOrWhiteSpace(request?.Url))
                return BadRequest("URL nije poslan.");

            var normalizedUrl = request.Url.Trim().TrimEnd('/');

            // Provjeri duplikat
            var exists = await _db.ReceiptRequests
                .AnyAsync(r => r.Url == normalizedUrl);

            if (exists)
                return Ok(new
                {
                    success = false,
                    message = "Ovaj račun je već ranije poslan. Hvala!"
                });

            var username = User.FindFirst(ClaimTypes.Name)?.Value ?? "anonimni";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

            var receipt = new ReceiptRequest
            {
                Url = normalizedUrl,
                IsProcessed = false,
                Processing = false,
                RetryCount = 0,
                LoginUsername = username,
                Ipaddress = ipAddress,
                InsertedAt = DateTime.Now
            };

            _db.ReceiptRequests.Add(receipt);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                receiptId = receipt.Id,
                message = "Hvala! Račun je primljen i biće obrađen."
            });
        }

        // POST api/receipt/submit-items
        // Mobilna app je sama scrapovala efiskalizaciju i šalje gotove stavke
        [HttpPost("submit-items")]
        public async Task<IActionResult> SubmitReceiptItems(
            [FromBody] SubmitReceiptItemsDto request)
        {
            if (string.IsNullOrWhiteSpace(request?.QrUrl))
                return BadRequest("QR URL nije poslan.");

            var normalizedUrl = request.QrUrl.Trim().TrimEnd('/');
            var username = User.FindFirst(ClaimTypes.Name)?.Value ?? "anonimni";
            var userId = int.Parse(
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            // Provjeri duplikat
            var exists = await _db.ReceiptRequests
                .AnyAsync(r => r.Url == normalizedUrl);

            if (exists)
                return Ok(new
                {
                    success = false,
                    message = "Ovaj račun je već ranije poslan."
                });

            // Snimi receipt request
            var receipt = new ReceiptRequest
            {
                Url = normalizedUrl,
                IsProcessed = false,
                Processing = false,
                RetryCount = 0,
                LoginUsername = username,
                Ipaddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                InsertedAt = DateTime.Now
            };

            _db.ReceiptRequests.Add(receipt);
            await _db.SaveChangesAsync();

            // Pokušaj da matchuješ stavke sa proizvodima u bazi
            var matchedItems = new List<object>();
            var unmatchedItems = new List<string>();

            if (request.Items != null && request.Items.Any())
            {
                var allProductNames = await _db.ProductNames.ToListAsync();

                foreach (var item in request.Items)
                {
                    var itemNameLower = item.Name.ToLower().Trim();

                    // Traži match u ProductNames
                    var match = allProductNames.FirstOrDefault(pn =>
                        (pn.DisplayName != null &&
                            pn.DisplayName.ToLower().Contains(itemNameLower)) ||
                        (pn.Name1 != null &&
                            pn.Name1.ToLower().Contains(itemNameLower)) ||
                        (pn.Name2 != null &&
                            pn.Name2.ToLower().Contains(itemNameLower)) ||
                        (pn.Name3 != null &&
                            pn.Name3.ToLower().Contains(itemNameLower)) ||
                        (pn.Name4 != null &&
                            pn.Name4.ToLower().Contains(itemNameLower)) ||
                        (pn.Name5 != null &&
                            pn.Name5.ToLower().Contains(itemNameLower))
                    );

                    if (match != null)
                    {
                        var product = await _db.Products
                            .FirstOrDefaultAsync(p => p.ProductNameId == match.Id);

                        if (product != null)
                        {
                            matchedItems.Add(new
                            {
                                productId = product.Id,
                                productName = match.DisplayName,
                                receiptName = item.Name,
                                price = item.Price,
                                quantity = item.Quantity
                            });
                        }
                        else
                        {
                            unmatchedItems.Add(item.Name);
                        }
                    }
                    else
                    {
                        unmatchedItems.Add(item.Name);
                    }
                }
            }

            return Ok(new
            {
                success = true,
                receiptId = receipt.Id,
                matchedCount = matchedItems.Count,
                unmatchedCount = unmatchedItems.Count,
                matchedItems,
                unmatchedItems,
                message = $"Obrađeno {matchedItems.Count} od " +
                    $"{(request.Items?.Count ?? 0)} stavki."
            });
        }

        // GET api/receipt/history
        // Historija skeniranih računa korisnika
        [HttpGet("history")]
        public async Task<IActionResult> GetHistory()
        {
            var username = User.FindFirst(ClaimTypes.Name)?.Value;

            var receipts = await _db.ReceiptRequests
                .Where(r => r.LoginUsername == username)
                .OrderByDescending(r => r.InsertedAt)
                .Select(r => new
                {
                    r.Id,
                    r.Url,
                    r.InsertedAt,
                    r.IsProcessed
                })
                .ToListAsync();

            return Ok(receipts);
        }
    }

    public class SubmitReceiptDto
    {
        public string Url { get; set; } = null!;
    }

    public class SubmitReceiptItemsDto
    {
        public string QrUrl { get; set; } = null!;
        public int? SellerId { get; set; }
        public List<ReceiptItemDto>? Items { get; set; }
    }

    public class ReceiptItemDto
    {
        public string Name { get; set; } = null!;
        public decimal Price { get; set; }
        public decimal Quantity { get; set; }
        public decimal? Discount { get; set; }
        public decimal? RegularPrice { get; set; }
    }
}