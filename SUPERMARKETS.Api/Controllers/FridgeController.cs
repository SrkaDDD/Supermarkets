using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FridgeController : ControllerBase
    {
        private readonly SupermarketsContext _db;
        private readonly IConfiguration _config;

        public FridgeController(SupermarketsContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        private int GetUserId() =>
            int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

        // GET api/fridge
        [HttpGet]
        public async Task<IActionResult> GetFridge()
        {
            var userId = GetUserId();

            var items = await _db.UserFridges
                .Include(f => f.Product)
                    .ThenInclude(p => p.ProductName)
                .Include(f => f.Product)
                    .ThenInclude(p => p.ProductPhotos)
                .Include(f => f.Product)
                    .ThenInclude(p => p.Packaging)
                .Where(f => f.AccountId == userId)
                .OrderByDescending(f => f.AddedDate)
                .ToListAsync();

            var result = items.Select(f => new
            {
                f.Id,
                f.ProductId,
                ProductName = f.Product.ProductName?.DisplayName,
                Photo = f.Product.ProductPhotos
                    .FirstOrDefault(p => p.Featured)?.Name
                    ?? f.Product.ProductPhotos.FirstOrDefault()?.Name,
                f.Quantity,
                Weight = f.Product.Packaging?.Weight,
                WeightType = f.Product.Packaging?.TypeOfWeight,
                f.AddedDate,
                f.AddedFromQr
            });

            return Ok(result);
        }

        // POST api/fridge/add
        [HttpPost("add")]
        public async Task<IActionResult> AddToFridge(
            [FromBody] AddToFridgeDto request)
        {
            var userId = GetUserId();

            // Provjeri da li proizvod postoji
            var product = await _db.Products
                .FirstOrDefaultAsync(p => p.Id == request.ProductId);
            if (product == null)
                return NotFound("Proizvod nije pronađen.");

            // Provjeri da li već postoji u frižideru
            var existing = await _db.UserFridges
                .FirstOrDefaultAsync(f =>
                    f.AccountId == userId &&
                    f.ProductId == request.ProductId);

            if (existing != null)
            {
                // Dodaj na postojeću količinu
                existing.Quantity = (existing.Quantity ?? 1) +
                    (request.Quantity ?? 1);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "Količina ažurirana." });
            }

            var item = new UserFridge
            {
                AccountId = userId,
                ProductId = request.ProductId,
                Quantity = request.Quantity ?? 1,
                AddedDate = DateTime.Now,
                AddedFromQr = request.FromQr
            };

            _db.UserFridges.Add(item);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, fridgeItemId = item.Id });
        }

        // POST api/fridge/add-from-receipt
        // Dodaj sve matchovane stavke iz računa u frižider
        [HttpPost("add-from-receipt")]
        public async Task<IActionResult> AddFromReceipt(
            [FromBody] AddFromReceiptDto request)
        {
            var userId = GetUserId();
            int added = 0;
            int updated = 0;

            foreach (var item in request.Items)
            {
                var existing = await _db.UserFridges
                    .FirstOrDefaultAsync(f =>
                        f.AccountId == userId &&
                        f.ProductId == item.ProductId);

                if (existing != null)
                {
                    existing.Quantity = (existing.Quantity ?? 1) +
                        (item.Quantity ?? 1);
                    updated++;
                }
                else
                {
                    _db.UserFridges.Add(new UserFridge
                    {
                        AccountId = userId,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity ?? 1,
                        AddedDate = DateTime.Now,
                        AddedFromQr = request.QrUrl
                    });
                    added++;
                }
            }

            await _db.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                added,
                updated,
                message = $"Dodano {added} novih, ažurirano {updated} proizvoda."
            });
        }

        // DELETE api/fridge/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> RemoveFromFridge(int id)
        {
            var userId = GetUserId();

            var item = await _db.UserFridges
                .FirstOrDefaultAsync(f =>
                    f.Id == id && f.AccountId == userId);

            if (item == null)
                return NotFound();

            _db.UserFridges.Remove(item);
            await _db.SaveChangesAsync();

            return Ok(new { success = true });
        }

        // DELETE api/fridge/clear
        [HttpDelete("clear")]
        public async Task<IActionResult> ClearFridge()
        {
            var userId = GetUserId();

            var items = await _db.UserFridges
                .Where(f => f.AccountId == userId)
                .ToListAsync();

            _db.UserFridges.RemoveRange(items);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                removed = items.Count
            });
        }

        // GET api/fridge/recipes?filter=keto
        [HttpGet("recipes")]
        public async Task<IActionResult> GetRecipes(string? filter = null)
        {
            var userId = GetUserId();

            // Uzmi sve proizvode iz frižidera
            var fridgeItems = await _db.UserFridges
                .Include(f => f.Product)
                    .ThenInclude(p => p.ProductName)
                .Where(f => f.AccountId == userId)
                .ToListAsync();

            if (!fridgeItems.Any())
                return BadRequest("Frižider je prazan. Dodajte proizvode prvo.");

            // Napravi listu namirnica
            var ingredients = fridgeItems
                .Where(f => f.Product.ProductName != null)
                .Select(f => f.Product.ProductName!.DisplayName)
                .Distinct()
                .ToList();

            var filterText = filter switch
            {
                "keto" => "keto dijeta (bez šećera i škroba)",
                "breakfast" => "doručak",
                "lunch" => "ručak",
                "dinner" => "večera",
                "fast" => "brza priprema (do 15 minuta)",
                "vegetarian" => "vegetarijansko",
                _ => "bilo koji obrok"
            };


            var prompt = $@"Na osnovu ovih namirnica iz frižidera:
{string.Join(", ", ingredients)}

Predloži 3 recepta za: {filterText}

Odgovori SAMO u JSON formatu, bez ikakvog teksta prije ili poslije:
{{
  ""recipes"": [
    {{
      ""name"": ""Naziv recepta"",
      ""prepTime"": ""15 min"",
      ""difficulty"": ""Lako"",
      ""ingredients"": [""sastojak 1"", ""sastojak 2""],
      ""steps"": [""korak 1"", ""korak 2""],
      ""missingIngredients"": [""sastojak koji nedostaje""]
    }}
  ]
}}";

            try
            {
                // Pozovi Claude API direktno preko HTTP
                var apiKey = _config["Anthropic:ApiKey"];
                var model = _config["Anthropic:Model"] ?? "claude-haiku-4-5-20251001";

                using var httpClient = new HttpClient();
                httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
                httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

                var requestBody = new
                {
                    model = model,
                    max_tokens = 1500,
                    messages = new[]
                    {
        new { role = "user", content = prompt }
    }
                };

                var json = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                var httpResponse = await httpClient.PostAsync(
                    "https://api.anthropic.com/v1/messages", content);

                var responseString = await httpResponse.Content.ReadAsStringAsync();

                if (!httpResponse.IsSuccessStatusCode)
                    return StatusCode(500, new { success = false, message = responseString });

                var responseJson = JsonSerializer.Deserialize<JsonElement>(responseString);
                var responseText = responseJson
                    .GetProperty("content")[0]
                    .GetProperty("text")
                    .GetString() ?? "{}";

                // Parsiraj JSON
                var clean = responseText
                    .Replace("```json", "")
                    .Replace("```", "")
                    .Trim();

                var recipes = JsonSerializer.Deserialize<JsonElement>(clean);

                // Snimi u bazu za historiju
                var fridgeRecipe = new FridgeRecipe
                {
                    AccountId = userId,
                    GeneratedAt = DateTime.Now,
                    Filter = filter,
                    RecipeJson = clean
                };
                _db.FridgeRecipes.Add(fridgeRecipe);
                await _db.SaveChangesAsync();

                return Ok(new
                {
                    filter,
                    ingredients,
                    recipes,
                    generatedAt = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Greška pri generisanju recepata.",
                    error = ex.Message
                });
            }
        }

        // GET api/fridge/recipes/history
        [HttpGet("recipes/history")]
        public async Task<IActionResult> GetRecipeHistory()
        {
            var userId = GetUserId();

            var history = await _db.FridgeRecipes
                .Where(r => r.AccountId == userId)
                .OrderByDescending(r => r.GeneratedAt)
                .Take(20)
                .Select(r => new
                {
                    r.Id,
                    r.Filter,
                    r.GeneratedAt
                })
                .ToListAsync();

            return Ok(history);
        }
    }

    public class AddToFridgeDto
    {
        public int ProductId { get; set; }
        public decimal? Quantity { get; set; }
        public string? FromQr { get; set; }
    }

    public class AddFromReceiptDto
    {
        public string? QrUrl { get; set; }
        public List<FridgeItemDto> Items { get; set; } = new();
    }

    public class FridgeItemDto
    {
        public int ProductId { get; set; }
        public decimal? Quantity { get; set; }
    }
}