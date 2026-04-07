using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using SUPERMARKETS.Api.Services;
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
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;

        private readonly IngredientTaxonomyService _taxonomy;
        private readonly IServiceScopeFactory _scopeFactory;

        public FridgeController(SupermarketsContext db, IConfiguration config, IHttpClientFactory httpClientFactory, IMemoryCache cache, IngredientTaxonomyService taxonomy, IServiceScopeFactory scopeFactory)
        {
            _db = db;
            _config = config;
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _taxonomy = taxonomy;
            _scopeFactory = scopeFactory;
        }

        // Helpers za userId
        private bool IsGoogleUser() =>
            User.FindFirst("auth_provider")?.Value == "google";

        private int? GetAccountId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(claim, out int id)) return id;
            return null;
        }

        private string? GetGoogleUserId()
        {
            if (!IsGoogleUser()) return null;
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        private IQueryable<UserFridge> GetUserFridgeQuery()
        {
            if (IsGoogleUser())
            {
                var googleId = GetGoogleUserId();
                return _db.UserFridges.Where(f => f.GoogleUserId == googleId);
            }
            else
            {
                var accountId = GetAccountId();
                return _db.UserFridges.Where(f => f.AccountId == accountId);
            }
        }

        // Hardcoded fraze koje jednoznačno označavaju nejestivi proizvod
        private static readonly HashSet<string> NonEdiblePhrases = new(StringComparer.OrdinalIgnoreCase)
        {
            "za usi",
        };

        // Normalizuje string: uklanja dijakritike i pretvara u lowercase
        // "smeće" → "smece", "Čaša" → "casa"
        private static string StripDiacritics(string s)
        {
            var normalized = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }

        // Parsira težinu/zapreminu iz naziva sa računa, npr. "COCA-COLA ZERO 2L" → (2, "l")
        // NxW format: "4X80G" → (320, "g") — 4 komada × 80g
        // X/1 format: "10/1" → (10, "kom") — 10 komada po paketu
        // Vraća null ako nema prepoznatljivog uzorka
        private static (decimal weight, string unit)? ParseWeightFromName(string name)
        {
            // X/1 uzorak mora biti provjeren PRVI (npr. "JAJA M 10/1" → 10 kom)
            var packMatch = Regex.Match(name, @"\b(\d+)/1\b");
            if (packMatch.Success &&
                decimal.TryParse(packMatch.Groups[1].Value, out var packCount) &&
                packCount > 1)
                return (packCount, "kom");

            // NxW uzorak: "4X80G", "2X250ML" → ukupna težina/zapremina
            var multiMatch = Regex.Match(name,
                @"\b(\d+)[xX](\d+(?:[.,]\d+)?)\s*(l|ml|kg|gr|g)\b",
                RegexOptions.IgnoreCase);
            if (multiMatch.Success &&
                decimal.TryParse(multiMatch.Groups[1].Value,
                    NumberStyles.Any, CultureInfo.InvariantCulture, out var count) &&
                decimal.TryParse(multiMatch.Groups[2].Value.Replace(',', '.'),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out var single))
            {
                var multiUnit = multiMatch.Groups[3].Value.ToLower() switch
                {
                    "gr" => "g",
                    var u => u
                };
                return (count * single, multiUnit);
            }

            // Standardni uzorak: "2L", "800G", "1.5kg"
            var match = Regex.Match(name,
                @"\b(\d+(?:[.,]\d+)?)\s*(l|ml|kg|gr|g)\b",
                RegexOptions.IgnoreCase);

            if (!match.Success) return null;

            if (!decimal.TryParse(match.Groups[1].Value.Replace(',', '.'),
                NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
                return null;

            var unit = match.Groups[2].Value.ToLower() switch
            {
                "gr" => "g",
                var u => u
            };

            return (value, unit);
        }

        private UserFridge CreateFridgeItem(string? naziv, int? productId,
            decimal quantity, string? qrUrl)
        {
            var item = new UserFridge
            {
                ProductId = productId,
                NazivStavke = naziv,
                Quantity = quantity,
                AddedDate = DateTime.Now,
                AddedFromQr = qrUrl
            };

            if (IsGoogleUser())
                item.GoogleUserId = GetGoogleUserId();
            else
                item.AccountId = GetAccountId();

            return item;
        }

        // GET api/fridge
        [HttpGet]
        public async Task<IActionResult> GetFridge()
        {
            var items = await GetUserFridgeQuery()
                .Include(f => f.Product)
                    .ThenInclude(p => p!.ProductName)
                .Include(f => f.Product)
                    .ThenInclude(p => p!.Packaging)
                .OrderByDescending(f => f.AddedDate)
                .ToListAsync();

            var productIds = items.Where(f => f.ProductId.HasValue)
                .Select(f => f.ProductId!.Value).Distinct().ToList();

            var photoMap = (await _db.ProductPhotos
                .Where(ph => productIds.Contains(ph.ProductId))
                .Select(ph => new { ph.ProductId, ph.Name, ph.Featured })
                .ToListAsync())
                .GroupBy(ph => ph.ProductId)
                .ToDictionary(g => g.Key,
                    g => g.FirstOrDefault(x => x.Featured == true) ?? g.FirstOrDefault());

            var result = items.Select(f =>
            {
                photoMap.TryGetValue(f.ProductId ?? 0, out var photo);
                return new
                {
                    f.Id,
                    f.ProductId,
                    f.NazivStavke,
                    ProductName = f.Product?.ProductName?.DisplayName ?? f.NazivStavke,
                    Photo = photo?.Name,
                    f.Quantity,
                    Weight = f.Product?.Packaging?.Weight,
                    WeightType = (f.WeightType != null && f.WeightType != "nepostojeci" ? f.WeightType : null)
                        ?? (f.Product?.Packaging?.TypeOfWeight != "nepostojeci"
                            ? f.Product?.Packaging?.TypeOfWeight
                            : null),
                    f.AddedDate,
                    f.AddedFromQr,
                    IsMatched = f.ProductId != null,
                    IsEdible = f.Product != null ? f.Product.IsEdible : true
                };
            });

            return Ok(result);
        }

        // POST api/fridge/add-from-scan
        [HttpPost("add-from-scan")]
        public async Task<IActionResult> AddFromScan([FromBody] AddFromScanDto request)
        {
            if (IsGoogleUser() && GetGoogleUserId() == null)
                return Unauthorized();
            if (!IsGoogleUser() && GetAccountId() == null)
                return Unauthorized();

            var validNazivi = request.Items
                .Where(i => !string.IsNullOrWhiteSpace(i.NazivStavke))
                .Select(i => i.NazivStavke!)
                .ToList();

            // Batch: svi mappinzi odjednom — GroupBy za duplikate
            var rawMappings = await _db.ReceiptItemMappings
                .Where(m => validNazivi.Contains(m.ReceiptName))
                .Select(m => new { m.ReceiptName, m.ProductId })
                .ToListAsync();

            var mappingDict = rawMappings
                .GroupBy(m => m.ReceiptName)
                .ToDictionary(g => g.Key, g => g.First().ProductId);

            // Provjeri koji ProductId-evi zaista postoje (orphaned mappinzi → null)
            var mappedProductIds = mappingDict.Values.Distinct().ToList();
            var validProductIds = await _db.Products
                .Where(p => mappedProductIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToHashSetAsync();

            // Batch: postojeći fridge itemi za validne productId-jeve
            var validMappedIds = mappedProductIds.Where(id => validProductIds.Contains(id)).ToList();
            var existingByProductId = await GetUserFridgeQuery()
                .Where(f => f.ProductId.HasValue && validMappedIds.Contains(f.ProductId!.Value))
                .ToDictionaryAsync(f => f.ProductId!.Value, f => f);

            // Batch: packaging info (WeightType + Weight) za množenje kom × gramaža
            var packagingMap = await _db.Products
                .Where(p => validMappedIds.Contains(p.Id))
                .Select(p => new
                {
                    p.Id,
                    WeightType = p.Packaging != null && p.Packaging.TypeOfWeight != "nepostojeci"
                        ? p.Packaging.TypeOfWeight
                        : (string?)null,
                    Weight = p.Packaging != null ? p.Packaging.Weight : (decimal?)null
                })
                .ToDictionaryAsync(p => p.Id, p => new { p.WeightType, p.Weight });

            int addedCount = 0;
            var newlyAddedItems = new List<UserFridge>();

            foreach (var item in request.Items)
            {
                if (string.IsNullOrWhiteSpace(item.NazivStavke)) continue;

                mappingDict.TryGetValue(item.NazivStavke, out var rawProductId);
                // Orphaned mapping (obrisani proizvod) → tretira se kao nepoznata stavka
                var effectiveProductId = rawProductId > 0 && validProductIds.Contains(rawProductId)
                    ? rawProductId
                    : (int?)null;

                if (effectiveProductId.HasValue && existingByProductId.TryGetValue(effectiveProductId.Value, out var existing))
                {
                    var addQty = item.Quantity ?? 1;
                    packagingMap.TryGetValue(effectiveProductId.Value, out var epkg);
                    if (addQty % 1 != 0)
                    {
                        // Vagani artikal → kg
                        existing.Quantity = (existing.Quantity ?? 0) + addQty;
                        existing.WeightType = "kg";
                    }
                    else if (epkg?.WeightType != null && epkg.WeightType != "kom"
                             && epkg.Weight.HasValue && epkg.Weight > 0)
                    {
                        // Komad s gramažom: dodaj u apsolutnim jedinicama (g ili ml)
                        existing.Quantity = (existing.Quantity ?? 0) + addQty * epkg.Weight.Value;
                        existing.WeightType = epkg.WeightType;
                    }
                    else
                    {
                        existing.Quantity = (existing.Quantity ?? 0) + addQty;
                        existing.WeightType = "kom";
                    }
                }
                else
                {
                    var receiptQty = item.Quantity ?? 1;
                    var finalQty = receiptQty;
                    string? finalWeightType = null;

                    if (effectiveProductId.HasValue)
                    {
                        packagingMap.TryGetValue(effectiveProductId.Value, out var pkg);
                        if (receiptQty % 1 != 0)
                        {
                            // Vagani artikal → kg
                            finalWeightType = "kg";
                        }
                        else if (pkg?.WeightType != null && pkg.WeightType != "kom"
                                 && pkg.Weight.HasValue && pkg.Weight > 0)
                        {
                            // Komad s gramažom: 1 kom × 280g = 280g
                            finalWeightType = pkg.WeightType;
                            finalQty = receiptQty * pkg.Weight.Value;
                        }
                        else
                        {
                            finalWeightType = "kom";
                        }
                    }

                    // Za neprepoznate: pokušaj parsirati mjeru iz naziva
                    // Npr. "TUNJ 4X80G" → 4×80 = 320g, "COCA-COLA 2L" → 2000ml
                    if (finalWeightType == null && !string.IsNullOrWhiteSpace(item.NazivStavke))
                    {
                        var parsed = ParseWeightFromName(item.NazivStavke!);
                        if (parsed.HasValue)
                        {
                            finalWeightType = parsed.Value.unit;
                            finalQty = receiptQty * parsed.Value.weight;
                        }
                    }

                    // Fallback: naziv nema mjeru (npr. "BANANA M", "KUPUS BIJELI")
                    // Decimalna količina sa računa → kg (vagani artikl), cijeli broj → kom
                    if (finalWeightType == null)
                    {
                        finalWeightType = receiptQty % 1 != 0 ? "kg" : "kom";
                    }

                    var newItem = CreateFridgeItem(
                        item.NazivStavke,
                        effectiveProductId,
                        finalQty,
                        request.ReceiptIic);

                    if (finalWeightType != null)
                        newItem.WeightType = finalWeightType;

                    _db.UserFridges.Add(newItem);
                    newlyAddedItems.Add(newItem);
                }

                addedCount++;
            }

            await _db.SaveChangesAsync();

            // Fire-and-forget: mapiraj nove fridge stavke na IngredientGroup (max 3 paralelna poziva)
            if (newlyAddedItems.Any())
            {
                _ = Task.Run(async () =>
                {
                    var sem = new SemaphoreSlim(3, 3);
                    var tasks = newlyAddedItems
                        .Where(ni => !string.IsNullOrEmpty(ni.NazivStavke))
                        .Select(async ni =>
                        {
                            await sem.WaitAsync();
                            try { await MapFridgeItemGroupAsync(ni.Id, ni.NazivStavke!); }
                            finally { sem.Release(); }
                        });
                    await Task.WhenAll(tasks);
                });
            }

            return Ok(new
            {
                message = $"Dodano {addedCount} stavki u frižider.",
                addedCount
            });
        }

        // POST api/fridge/add
        [HttpPost("add")]
        public async Task<IActionResult> AddToFridge([FromBody] AddToFridgeDto request)
        {
            var existing = await GetUserFridgeQuery()
                .FirstOrDefaultAsync(f => f.ProductId == request.ProductId);

            if (existing != null)
            {
                existing.Quantity = (existing.Quantity ?? 1) + (request.Quantity ?? 1);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "Količina ažurirana." });
            }

            var item = CreateFridgeItem(null, request.ProductId,
                request.Quantity ?? 1, request.FromQr);

            if (!string.IsNullOrWhiteSpace(request.WeightType))
                item.WeightType = request.WeightType;

            _db.UserFridges.Add(item);
            await _db.SaveChangesAsync();

            // Fire-and-forget: mapiraj na IngredientGroup
            var pName = await _db.ProductNames
                .Where(pn => pn.Products.Any(p => p.Id == request.ProductId))
                .Select(pn => pn.Name1)
                .FirstOrDefaultAsync();
            if (!string.IsNullOrEmpty(pName))
                _ = MapFridgeItemGroupAsync(item.Id, pName);

            return Ok(new { success = true, fridgeItemId = item.Id });
        }

        // DELETE api/fridge/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> RemoveFromFridge(int id)
        {
            var item = await GetUserFridgeQuery()
                .FirstOrDefaultAsync(f => f.Id == id);

            if (item == null) return NotFound();

            _db.UserFridges.Remove(item);
            await _db.SaveChangesAsync();

            return Ok(new { success = true });
        }

        // DELETE api/fridge/clear
        [HttpDelete("clear")]
        public async Task<IActionResult> ClearFridge()
        {
            var items = await GetUserFridgeQuery().ToListAsync();
            _db.UserFridges.RemoveRange(items);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, removed = items.Count });
        }

        // GET api/fridge/recipe-status — vraća stanje poena korisnika
        [HttpGet("recipe-status")]
        public async Task<IActionResult> GetRecipeStatus()
        {
            var query = IsGoogleUser()
                ? _db.UserPoints.Where(p => p.GoogleUserId == GetGoogleUserId())
                : _db.UserPoints.Where(p => p.AccountId == GetAccountId());

            var points = await query.SumAsync(p => p.Points);
            return Ok(new { pointsBalance = Math.Max(0, points) });
        }

        // GET api/fridge/saved-recipes — recepti koje je korisnik pogledao/sačuvao u zadnjih 7 dana
        [HttpGet("saved-recipes")]
        public async Task<IActionResult> GetSavedRecipes()
        {
            var cutoff = DateTime.Now.AddDays(-7);
            var query = IsGoogleUser()
                ? _db.FridgeRecipes.Where(r => r.GoogleUserId == GetGoogleUserId() && r.GeneratedAt >= cutoff)
                : _db.FridgeRecipes.Where(r => r.AccountId == GetAccountId() && r.GeneratedAt >= cutoff);

            var recipes = await query
                .OrderByDescending(r => r.GeneratedAt)
                .Select(r => new { r.Id, r.Filter, r.GeneratedAt, r.RecipeJson })
                .ToListAsync();

            return Ok(new { recipes });
        }

        // POST api/fridge/save-recipe — sačuvaj recept (naziv + tekst koji je AI generisao)
        [HttpPost("save-recipe")]
        public async Task<IActionResult> SaveRecipe([FromBody] SaveRecipeRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.RecipeName))
                return BadRequest("Naziv recepta je obavezan.");

            var entry = new FridgeRecipe
            {
                AccountId    = IsGoogleUser() ? null : GetAccountId(),
                GoogleUserId = IsGoogleUser() ? GetGoogleUserId() : null,
                GeneratedAt  = DateTime.Now,
                Filter       = request.RecipeName,
                RecipeJson   = request.RecipeText ?? ""
            };
            _db.FridgeRecipes.Add(entry);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, id = entry.Id });
        }

        // POST api/fridge/add-custom
        [HttpPost("add-custom")]
        public async Task<IActionResult> AddCustomItem([FromBody] AddCustomItemDto request)
        {
            if (string.IsNullOrWhiteSpace(request.NazivStavke))
                return BadRequest(new { message = "Naziv stavke je obavezan." });

            var naziv = request.NazivStavke.Trim();

            var existing = await GetUserFridgeQuery()
                .FirstOrDefaultAsync(f => f.ProductId == null &&
                                          f.NazivStavke != null &&
                                          f.NazivStavke.ToLower() == naziv.ToLower());

            if (existing != null)
            {
                existing.Quantity = (existing.Quantity ?? 1) + (request.Quantity ?? 1);
                await _db.SaveChangesAsync();
                return Ok(new { success = true, message = "Količina ažurirana.", fridgeItemId = existing.Id });
            }

            var item = CreateFridgeItem(naziv, null, request.Quantity ?? 1, null);
            if (!string.IsNullOrWhiteSpace(request.WeightType))
                item.WeightType = request.WeightType;
            _db.UserFridges.Add(item);
            await _db.SaveChangesAsync();

            // Fire-and-forget: mapiraj na IngredientGroup
            _ = MapFridgeItemGroupAsync(item.Id, naziv);

            return Ok(new { success = true, fridgeItemId = item.Id });
        }

        // GET api/fridge/recipes
        [HttpGet("recipes")]
        public async Task<IActionResult> GetRecipes(
            string? mealType = null,
            string? cuisine = null,
            string? dietary = null)
        {

            var fridgeItems = await GetUserFridgeQuery()
                .Include(f => f.Product)
                    .ThenInclude(p => p!.ProductName)
                .ToListAsync();

            if (!fridgeItems.Any())
                return BadRequest(new { message = "Frižider je prazan." });

            var ingredients = fridgeItems
                .Where(f => f.Product?.ProductName != null)
                .Select(f => f.Product!.ProductName!.DisplayName)
                .Concat(fridgeItems
                    .Where(f => f.Product == null && f.NazivStavke != null)
                    .Select(f => f.NazivStavke!))
                .Distinct()
                .ToList();

            var mealTypeText = mealType switch
            {
                "breakfast" => "doručak",
                "lunch" => "ručak",
                "dinner" => "večera",
                "snack" => "užina / snack",
                "smoothie" => "smoothie ili osvježavajući napitak",
                "protein_shake" => "proteinski šejk ili energetski napitak",
                _ => "bilo koji obrok"
            };

            var cuisineText = cuisine switch
            {
                "montenegrin" => "tradicionalna crnogorska kuhinja",
                "serbian" => "srpska kuhinja",
                "greek" => "grčka mediteranska kuhinja",
                "italian" => "italijanska kuhinja",
                "french" => "francuska kuhinja",
                "hungarian" => "mađarska kuhinja",
                _ => "mediteranska kuhinja"
            };

            var dietaryClause = dietary switch
            {
                "keto" => "\nPosebni zahtjev: keto dijeta (bez šećera i škroba, bogato mastima i proteinima).",
                "low_calorie" => "\nPosebni zahtjev: niskokalorično (lagana jela, malo masti, do 400 kcal).",
                "high_calorie" => "\nPosebni zahtjev: visokokalorično (energetski bogato, idealno za sportiste).",
                "vegetarian" => "\nPosebni zahtjev: vegetarijansko (bez mesa i ribe).",
                _ => ""
            };

            var filterSummary = $"{mealType ?? "any"}|{cuisine ?? "any"}|{dietary ?? "none"}";

            var prompt = $@"Ti si lični kuvar koji generiše recepte na osnovu dostupnih namirnica.

Namirnice u frižideru: {string.Join(", ", ingredients)}

Generiši 3 recepta za: {mealTypeText}
Stil kuhinje: {cuisineText}{dietaryClause}

Koristi dostupne namirnice što je više moguće. Ako neka osnovna namirnica nedostaje, navedi je u missingIngredients.

Odgovori SAMO u JSON formatu, bez teksta prije ili poslije:
{{
  ""recipes"": [
    {{
      ""name"": ""Naziv recepta"",
      ""prepTime"": ""10 min"",
      ""cookTime"": ""20 min"",
      ""difficulty"": ""Lako"",
      ""calories"": ""~350 kcal"",
      ""ingredients"": [""200g piletine"", ""2 jaja"", ""so po ukusu""],
      ""steps"": [""Korak 1..."", ""Korak 2..."", ""Korak 3...""],
      ""missingIngredients"": [""maslinovo ulje""],
      ""tip"": ""Kratki savjet kuvara za bolje jelo""
    }}
  ]
}}";

            try
            {
                var apiKey = _config["Anthropic:ApiKey"];
                var model = _config["Anthropic:Model"] ?? "claude-haiku-4-5-20251001";

                var httpClient = _httpClientFactory.CreateClient();
                httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
                httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

                var requestBody = new
                {
                    model,
                    max_tokens = 2000,
                    messages = new[] { new { role = "user", content = prompt } }
                };

                var httpResponse = await httpClient.PostAsync(
                    "https://api.anthropic.com/v1/messages",
                    new StringContent(JsonSerializer.Serialize(requestBody),
                        System.Text.Encoding.UTF8, "application/json"));

                var responseString = await httpResponse.Content.ReadAsStringAsync();

                if (!httpResponse.IsSuccessStatusCode)
                    return StatusCode(500, new { success = false, message = responseString });

                var responseJson = JsonSerializer.Deserialize<JsonElement>(responseString);
                var responseText = responseJson
                    .GetProperty("content")[0]
                    .GetProperty("text")
                    .GetString() ?? "{}";

                var clean = responseText
                    .Replace("```json", "").Replace("```", "").Trim();

                var recipes = JsonSerializer.Deserialize<JsonElement>(clean);

                var fridgeRecipe = new FridgeRecipe
                {
                    AccountId = IsGoogleUser() ? null : GetAccountId(),
                    GoogleUserId = IsGoogleUser() ? GetGoogleUserId() : null,
                    GeneratedAt = DateTime.Now,
                    Filter = filterSummary,
                    RecipeJson = clean
                };
                _db.FridgeRecipes.Add(fridgeRecipe);
                await _db.SaveChangesAsync();

                return Ok(new
                {
                    mealType,
                    cuisine,
                    dietary,
                    ingredients,
                    recipes,
                    generatedAt = DateTime.Now
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, error = ex.Message });
            }
        }

        // Vraća skup karakterističnih riječi iz naziva nejestivih proizvoda (keširano 6h)
        private async Task<HashSet<string>> GetNonEdibleWordsAsync()
        {
            const string CacheKey = "nonedible_words";
            if (_cache.TryGetValue(CacheKey, out HashSet<string>? cached) && cached != null)
                return cached;

            // Uzmi nazive nejestivih i jestivih aktivnih proizvoda
            var nonEdibleNames = await _db.ProductNames
                .Where(pn => pn.Products.Any(p => p.Status == true && p.IsEdible == false))
                .Select(pn => pn.DisplayName)
                .ToListAsync();

            var edibleNames = await _db.ProductNames
                .Where(pn => pn.Products.Any(p => p.Status == true && p.IsEdible == true))
                .Select(pn => pn.DisplayName)
                .ToListAsync();

            // Izvuci riječi iz jestivih — ove NE smiju biti u detektoru
            var edibleWords = new HashSet<string>();
            foreach (var name in edibleNames)
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                foreach (var word in name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    var w = StripDiacritics(word.Trim('.', ',', '-', '/', '(', ')'));
                    if (w.Length >= 5)
                        edibleWords.Add(w);
                }
            }

            // Izvuci riječi iz nejestivih — ali samo one koje NISU u jestivih
            // (npr. "pileća" je i u pet food i u human food → izbaci)
            var words = new HashSet<string>();
            foreach (var name in nonEdibleNames)
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                foreach (var word in name.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    var w = StripDiacritics(word.Trim('.', ',', '-', '/', '(', ')'));
                    if (w.Length >= 5 && !edibleWords.Contains(w))
                        words.Add(w);
                }
            }

            // Hardcoded kratke/ambivalentne ne-jestive riječi koje DB detekcija ne bi uhvatila
            foreach (var w in new[]
            {
                // Vrećice / krpe
                "kesa", "kese", "krpa", "krpe",
                // Higijena tijela
                "vata", "gaze", "pelena",
                "kosu", "kose",   // za kosu (šampon, gel...)
                "zube", "zubu",   // za zube
                "nokte", "nokti", // lak za nokte
                // Kozmetika / gel
                "gel",            // gel za kosu, gel za tuširanje...
                "usi",            // štapići za uši
            })
                words.Add(w);

            _cache.Set(CacheKey, words, TimeSpan.FromHours(6));
            return words;
        }

        private async Task<int> GetFridgeRecipeCountAsync()
        {
            if (IsGoogleUser())
            {
                var googleId = GetGoogleUserId();
                return await _db.FridgeRecipes.CountAsync(r => r.GoogleUserId == googleId);
            }
            else
            {
                var accountId = GetAccountId();
                return await _db.FridgeRecipes.CountAsync(r => r.AccountId == accountId);
            }
        }

        // Fire-and-forget helper: mapira fridge stavku na IngredientGroup koristeći Sonnet
        private async Task MapFridgeItemGroupAsync(int fridgeItemId, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var taxonomy = scope.ServiceProvider.GetRequiredService<IngredientTaxonomyService>();
                var db = scope.ServiceProvider.GetRequiredService<SupermarketsContext>();
                var groupId = await taxonomy.MapProductToGroupAsync(name);
                if (groupId.HasValue)
                {
                    var fi = await db.UserFridges.FindAsync(fridgeItemId);
                    if (fi != null)
                    {
                        fi.IngredientGroupId = groupId;
                        await db.SaveChangesAsync();
                    }
                }
            }
            catch { /* timeout ili greška — ignorisati */ }
        }

        // GET api/fridge/pantry — vraća listu svih pantry stavki s IsChecked za korisnika
        // isFirstTime = true ako korisnik nikad nije postavio pantry (nema ni jedne IsPantry stavke)
        [HttpGet("pantry")]
        public async Task<IActionResult> GetPantry()
        {
            var userItems = await GetUserFridgeQuery()
                .Where(f => f.IsPantry)
                .Select(f => f.NazivStavke)
                .ToListAsync();

            var isFirstTime = !userItems.Any();
            var checkedNazivi = userItems.ToHashSet();

            var result = PantryDefinitions.Select(d => new
            {
                key       = d.Key,
                label     = d.Label,
                isChecked = checkedNazivi.Contains(d.Naziv),
            }).ToList();

            return Ok(new { isFirstTime, items = result });
        }

        // POST api/fridge/pantry — snima korisnikove odabrane pantry stavke
        [HttpPost("pantry")]
        public async Task<IActionResult> SavePantry([FromBody] SavePantryRequest request)
        {
            // Obriši postojeće pantry stavke
            var existing = await GetUserFridgeQuery()
                .Where(f => f.IsPantry)
                .ToListAsync();
            _db.UserFridges.RemoveRange(existing);

            // Dodaj nove
            var isGoogle  = IsGoogleUser();
            var accountId = isGoogle ? (int?)null : GetAccountId();
            var googleId  = isGoogle ? GetGoogleUserId() : null;

            var checkedKeys = request.CheckedKeys?.ToHashSet() ?? new HashSet<string>();
            foreach (var def in PantryDefinitions.Where(d => checkedKeys.Contains(d.Key)))
            {
                _db.UserFridges.Add(new UserFridge
                {
                    AccountId    = accountId,
                    GoogleUserId = googleId,
                    IsPantry     = true,
                    NazivStavke  = def.Naziv,
                    AddedDate    = DateTime.UtcNow,
                });
            }

            await _db.SaveChangesAsync();
            return Ok(new { saved = checkedKeys.Count });
        }

        // POST api/fridge/cuisine-availability — hybrid GroupId + text matching
        [HttpPost("cuisine-availability")]
        public async Task<IActionResult> GetCuisineAvailability([FromBody] CuisineAvailabilityRequest? request)
        {
            // 1. Fridge items
            var fridgeItems = await GetUserFridgeQuery()
                .Include(f => f.Product).ThenInclude(p => p!.ProductName)
                .ToListAsync();

            if (!fridgeItems.Any())
                return Ok(new { cuisines = Array.Empty<object>() });

            var (fridgeGroupIds, fridgeParentGroupIds, perItemStems) = await BuildFridgeSetsAsync(fridgeItems);

            // 2. Sva jela s sastojcima — cache 2h (statički podaci)
            var allMeals = await GetOrCreateMealCacheAsync();

            // Filtriraj po mealType i dietary (isti kao suggest) da chip i rezultati budu konzistentni
            var mealsToCount = allMeals!.AsEnumerable();
            if (!string.IsNullOrEmpty(request?.MealType))
                mealsToCount = mealsToCount.Where(m => m.MealType == request.MealType);
            if (request?.Dietary is "vegan" or "vegetarian")
                mealsToCount = mealsToCount.Where(m => m.IsFasting);

            // 3. Izračunaj dostupnost po kuhinji
            var cuisines = mealsToCount
                .GroupBy(m => m.CuisineKey)
                .Select(g =>
                {
                    int available = 0, almostAvailable = 0;
                    foreach (var meal in g)
                    {
                        var missing = meal.RequiredIng
                            .Count(ing => !IngredientAvailable(ing, fridgeGroupIds, fridgeParentGroupIds, perItemStems));
                        if (missing == 0) available++;
                        else if (missing <= 2) almostAvailable++;
                    }
                    return new
                    {
                        cuisineKey      = g.Key,
                        available,
                        almostAvailable,
                        total           = g.Count()
                    };
                })
                .ToList();

            return Ok(new { cuisines });
        }

        // ── Text-matching helpers ─────────────────────────────────────────────────

        // Predefinisana lista namirnica iz ostave koje korisnik može čekirati pri prvom pokretanju Šefa
        private record PantryItemDef(string Key, string Label, string Naziv);

        private static readonly List<PantryItemDef> PantryDefinitions = new()
        {
            new("voda",           "Voda",               "voda"),
            new("so",             "So / Sol",            "so"),
            new("ulje",           "Ulje",                "ulje"),
            new("maslinovo_ulje", "Maslinovo ulje",      "maslinovo ulje"),
            new("biber",          "Crni biber",          "biber"),
            new("luk",            "Luk",                 "luk"),
            new("bijeli_luk",     "Bijeli luk",          "bijeli luk"),
            new("ocat",           "Ocat",                "ocat"),
            new("origano",        "Origano",             "origano"),
            new("timijan",        "Timijan",             "timijan"),
            new("ruzmarin",       "Ruzmarin",            "ruzmarin"),
            new("lovor",          "Lovorov list",        "lovor"),
            new("cimet",          "Cimet",               "cimet"),
            new("kurkuma",        "Kurkuma",             "kurkuma"),
            new("paprika_zacin",  "Paprika (začin)",     "paprika"),
            new("vanila",         "Vanila",              "vanila"),
            new("soda",           "Soda bikarbona",      "soda"),
            new("zacini",         "Mješavina začina",    "zacini"),
        };

        // AlwaysAvailableWords je zamijenjen korisničkim pantry sistemom.
        // Prazan set — ništa nije automatski dostupno.
        private static readonly HashSet<string> AlwaysAvailableWords = new(StringComparer.OrdinalIgnoreCase);

        private static string MakeIngredientStem(string word)
        {
            var len = word.Length;
            var stemLen = Math.Min(len, Math.Max(3, len - 2));
            return word[..stemLen];
        }

        private static bool StemInItemStems(string stem, HashSet<string> itemStems) =>
            itemStems.Contains(stem) ||
            (stem.Length >= 4 && itemStems.Any(fs => fs.StartsWith(stem) || stem.StartsWith(fs)));

        private static bool IngredientInFridge(string ingredient, List<HashSet<string>> perItemStems)
        {
            var ingNorm = StripDiacritics(ingredient.ToLowerInvariant().Trim());
            var words   = ingNorm.Split(new[] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries)
                                 .Where(w => w.Length >= 2)
                                 .ToList();
            if (!words.Any()) return false;

            // AlwaysAvailableWords je prazan — zamijenjeno pantry sistemom.
            // Pantry stavke su u perItemStems kao posebni itemi (IsPantry=true).
            if (words.Any(w => AlwaysAvailableWords.Contains(w)))
                return true;

            // Per-item provjera: JEDAN item frižidera mora imati SVE tražene stemove.
            // Sprječava cross-item false positive (suvo=PECENICA SUVA + meso=PANCETA MESO).
            var wordStems = words.Select(MakeIngredientStem).ToList();
            return perItemStems.Any(itemStems =>
                wordStems.All(ws => StemInItemStems(ws, itemStems)));
        }

        private class IngInfo
        {
            public string Name          { get; set; } = "";
            public int?   GroupId       { get; set; }
            public int?   ParentGroupId { get; set; }
        }

        private class CachedMealInfo
        {
            public int          Id          { get; set; }
            public string       Name        { get; set; } = "";
            public string       CuisineKey  { get; set; } = "";
            public string       MealType    { get; set; } = "";
            public bool         IsFasting   { get; set; }
            public List<IngInfo> RequiredIng { get; set; } = new();
        }

        // Za chip-ove: dostupno = text match ili isti leaf GroupId (imaš sličan sastojak)
        private static bool IngredientAvailable(IngInfo ing, HashSet<int> fridgeGroupIds, HashSet<int> fridgeParentGroupIds, List<HashSet<string>> perItemStems)
        {
            if (IngredientInFridge(ing.Name, perItemStems)) return true;
            if (ing.GroupId.HasValue && fridgeGroupIds.Contains(ing.GroupId.Value)) return true;
            return false;
        }

        // Trostepena klasifikacija: Available / Substitute / Missing
        // Available  = imaš tačno taj sastojak (text match per-item)
        // Substitute = imaš nešto sličnog (isti leaf GroupId) — npr. trapist za parmezan
        // Missing    = nemaš ništa ni blizu toga
        private enum IngStatus { Available, Substitute, Missing }

        private static IngStatus ClassifyIngredient(IngInfo ing, HashSet<int> fridgeGroupIds, HashSet<int> fridgeParentGroupIds, List<HashSet<string>> perItemStems)
        {
            // Tačan match: sve riječi sastojka nađene u ISTOJ stavci frižidera
            if (IngredientInFridge(ing.Name, perItemStems))
                return IngStatus.Available;

            // Isti leaf GroupId = sličan sastojak iste kategorije (zamjena, ne original)
            // Npr. domaći sir (71) za mocarelu (71), trapist (68) za parmezan (68)
            if (ing.GroupId.HasValue && fridgeGroupIds.Contains(ing.GroupId.Value))
                return IngStatus.Substitute;

            return IngStatus.Missing;
        }

        // Gradi setove GroupId-ova iz frižidera + parent GroupId-ova + per-item stems
        // per-item stems: svaka stavka ima VLASTITI set stemova.
        // IngredientInFridge provjerava da li JEDAN item sadrži SVE tražene stemove,
        // čime se sprječavaju false positive gdje "suv"(PECENICA SUVA) + "mes"(PANCETA MESO)
        // lažno matchuju "suvo meso".
        private async Task<(HashSet<int> groupIds, HashSet<int> parentGroupIds, List<HashSet<string>> perItemStems)> BuildFridgeSetsAsync(List<UserFridge> fridgeItems)
        {
            var groupIds = fridgeItems
                .Where(f => f.IngredientGroupId.HasValue)
                .Select(f => f.IngredientGroupId!.Value)
                .ToHashSet();

            HashSet<int> parentGroupIds;
            if (groupIds.Any())
            {
                var groupIdList = groupIds.ToList();
                parentGroupIds = (await _db.IngredientGroups
                    .Where(g => groupIdList.Contains(g.Id) && g.ParentId.HasValue)
                    .Select(g => g.ParentId!.Value)
                    .ToListAsync())
                    .ToHashSet();
            }
            else
            {
                parentGroupIds = new HashSet<int>();
            }

            // Per-item stems: svaka stavka frižidera dobija vlastiti HashSet stemova
            var perItemStems = fridgeItems
                .Select(f => StripDiacritics((f.Product?.ProductName?.Name1 ?? f.NazivStavke ?? "").ToLowerInvariant()))
                .Where(n => !string.IsNullOrEmpty(n))
                .Select(n => n.Split(new[] { ' ', '-', '/' }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(w => w.Length >= 2)
                    .Select(MakeIngredientStem)
                    .ToHashSet())
                .ToList();

            return (groupIds, parentGroupIds, perItemStems);
        }

        // Cache sva jela s GroupId i ParentGroupId — 2h TTL
        private async Task<List<CachedMealInfo>?> GetOrCreateMealCacheAsync()
        {
            return await _cache.GetOrCreateAsync("meal_ingredients_v3", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(2);

                // Parent mapa: GroupId → ParentGroupId
                var parentMap = await _db.IngredientGroups
                    .Where(g => g.ParentId.HasValue)
                    .Select(g => new { g.Id, g.ParentId })
                    .ToDictionaryAsync(g => g.Id, g => g.ParentId!.Value);

                var meals = await _db.Meals
                    .Include(m => m.Cuisine)
                    .Include(m => m.MealIngredients).ThenInclude(mi => mi.RecipeIngredient)
                    .Select(m => new CachedMealInfo
                    {
                        Id         = m.Id,
                        Name       = m.Name,
                        CuisineKey = m.Cuisine.CuisineKey,
                        MealType   = m.MealType,
                        IsFasting  = m.IsFasting,
                        RequiredIng = m.MealIngredients
                            .Where(mi => !mi.IsOptional)
                            .Select(mi => new IngInfo
                            {
                                Name    = mi.RecipeIngredient.Name,
                                GroupId = mi.RecipeIngredient.GroupId
                            })
                            .ToList()
                    })
                    .ToListAsync();

                // Popuni ParentGroupId u memoriji
                foreach (var meal in meals)
                    foreach (var ing in meal.RequiredIng)
                        if (ing.GroupId.HasValue && parentMap.TryGetValue(ing.GroupId.Value, out var pid))
                            ing.ParentGroupId = pid;

                return meals;
            });
        }

        // POST api/fridge/suggest — GroupId hierarchy matching (bez AI)
        [HttpPost("suggest")]
        public async Task<IActionResult> SuggestMeals([FromBody] SuggestRequest request)
        {
            // 1. Fridge items
            var fridgeItems = await GetUserFridgeQuery()
                .Include(f => f.Product).ThenInclude(p => p!.ProductName)
                .ToListAsync();

            if (!fridgeItems.Any())
                return Ok(new { suggestions = Array.Empty<object>() });

            var (fridgeGroupIds, fridgeParentGroupIds, perItemStems) = await BuildFridgeSetsAsync(fridgeItems);

            // 2. Filtriraj po mealType / cuisine / dietary
            var idQuery = _db.Meals.AsQueryable();

            if (!string.IsNullOrEmpty(request.MealType))
                idQuery = idQuery.Where(m => m.MealType == request.MealType);

            if (!string.IsNullOrEmpty(request.Cuisine))
                idQuery = idQuery.Where(m => m.Cuisine.CuisineKey == request.Cuisine);

            if (request.Dietary is "vegan" or "vegetarian")
                idQuery = idQuery.Where(m => m.IsFasting);

            var allIds = await idQuery.Select(m => m.Id).ToHashSetAsync();

            if (!allIds.Any())
                return Ok(new { suggestions = Array.Empty<object>() });

            // 3. Cache sva jela (s ParentGroupId)
            var allMeals = await GetOrCreateMealCacheAsync();

            // 4. Trostepena klasifikacija: Available / Substitute / Missing
            var top7 = allMeals!
                .Where(m => allIds.Contains(m.Id))
                .Select(m =>
                {
                    var missingList    = new List<string>();
                    var substituteList = new List<string>();
                    foreach (var ing in m.RequiredIng)
                    {
                        var status = ClassifyIngredient(ing, fridgeGroupIds, fridgeParentGroupIds, perItemStems);
                        if (status == IngStatus.Missing)       missingList.Add(ing.Name);
                        else if (status == IngStatus.Substitute) substituteList.Add(ing.Name);
                    }
                    return (m.Id, m.Name, missingList, substituteList);
                })
                // Primarno: najmanje missing; sekundarno: najmanje zamjena
                .OrderBy(x => x.missingList.Count)
                .ThenBy(x => x.substituteList.Count)
                .Take(7)
                .ToList();

            var suggestions = top7.Select((r, idx) => new
            {
                id          = idx + 1,
                mealId      = r.Id,
                name        = r.Name,
                available   = r.missingList.Count == 0 && r.substituteList.Count == 0,
                missing     = r.missingList,
                substitutes = r.substituteList
            }).ToList();

            return Ok(new { suggestions });
        }

        // POST api/fridge/recipe-stream — Sonnet streaming recept
        [HttpPost("recipe-stream")]
        public async Task RecipeStream([FromBody] RecipeStreamRequest request)
        {
            var fridgeItems = await GetUserFridgeQuery()
                .Include(f => f.Product).ThenInclude(p => p!.ProductName)
                .ToListAsync();

            var ingredients = fridgeItems
                .Select(f => f.Product?.ProductName?.Name1 ?? f.NazivStavke ?? "")
                .Where(n => !string.IsNullOrEmpty(n))
                .Distinct()
                .ToList();

            var healthNote = BuildHealthNote(request.Health);

            var cuisineContext = request.Cuisine switch
            {
                "argentinian" => "Argentinska kuhinja — asado kultura, chimichurri, dulce de leche",
                "japanese"    => "Japanska kuhinja — umami, preciznost, balans ukusa",
                "thai"        => "Tajlandska kuhinja — slatkasto-ljuto-kiselo, lemongrass, kokos",
                "indian"      => "Indijska kuhinja — začini, duboki ukusi, curry paste",
                "mexican"     => "Meksička kuhinja — svježa salsa, lime, cilantro, tortilla",
                "french"      => "Francuska kuhinja — tehnike, redukcije, beur blanc, bistro stil",
                "italian"     => "Italijanska kuhinja — kvalitetni sastojci, jednostavnost, pasta, risoto",
                "chinese"     => "Kineska kuhinja — wok tehnika, umami, ravnoteža jang i jin",
                "greek"       => "Grčka kuhinja — maslinovo ulje, feta, svježe začinsko bilje",
                "balkan"      => "Balkanska kuhinja — domaći recepti, dimljeno meso, pite, sarme",
                _             => ""
            };

            var prompt = $@"Ti si profesionalni kuvar. Napiši KRATAK i PREGLEDAN recept za: {request.MealName}

Dostupne namirnice: {string.Join(", ", ingredients)}
{(string.IsNullOrEmpty(cuisineContext) ? "" : $"Stil kuhinje: {cuisineContext}")}
{(request.Dietary != null ? $"Dijeta: {request.Dietary}" : "")}
{healthNote}

VAŽNO — forma prikaza (aplikacija NE renderuje markdown, koristi SAMO ove simbole):

Počni odmah sa:
[emoji] NAZIV JELA
[jedna apetitna rečenica opisa]

⏱ Priprema: X min  ·  Kuhanje: X min  ·  Porcije: X

━━ SASTOJCI ━━
• namirnica — količina
• namirnica — količina
[ako nešto nedostaje napiši: * umjesto toga možeš koristiti: ...]

━━ PRIPREMA ━━
1. Korak — konkretan, precizan, sa temperaturom/vremenom gdje treba
2. Korak
3. Korak
[max 6-7 koraka]

💡 Šefov trik: jedna rečenica koja diže jelo na viši nivo

🍽 Serviranje: jedna rečenica

PRAVILA:
- Bez ikakvog markdown-a: bez **, bez ##, bez ---, bez []
- Kratko i jasno — recept treba stati na ekran telefona
- Koraci moraju biti konkretni (""Prži 3 min na srednje jakoj vatri"" ne ""Prži do gotovosti"")";


            Response.Headers["Content-Type"] = "text/event-stream";
            Response.Headers["Cache-Control"] = "no-cache";
            Response.Headers["X-Accel-Buffering"] = "no";

            var apiKey = _config["Anthropic:ApiKey"];
            // Haiku — brži, fokusiran na konkretan naziv jela koji Haiku sugestuje
            const string model = "claude-haiku-4-5-20251001";
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromSeconds(60);
            httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
            httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

            var reqBody = new { model, max_tokens = 1200, stream = true,
                messages = new[] { new { role = "user", content = prompt } } };

            var httpReq = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages");
            httpReq.Content = new StringContent(JsonSerializer.Serialize(reqBody), Encoding.UTF8, "application/json");

            using var httpResponse = await httpClient.SendAsync(httpReq, HttpCompletionOption.ResponseHeadersRead);
            if (!httpResponse.IsSuccessStatusCode)
            {
                Response.StatusCode = 500;
                return;
            }

            var fullText = new StringBuilder();
            using var stream = await httpResponse.Content.ReadAsStreamAsync();
            using var reader = new StreamReader(stream);

            while (!reader.EndOfStream && !HttpContext.RequestAborted.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrEmpty(line) || !line.StartsWith("data: ")) continue;
                var data = line[6..];
                if (data == "[DONE]") break;
                try
                {
                    var evt = JsonSerializer.Deserialize<JsonElement>(data);
                    if (evt.TryGetProperty("type", out var type) && type.GetString() == "content_block_delta")
                        if (evt.TryGetProperty("delta", out var delta) && delta.TryGetProperty("text", out var textProp))
                        {
                            var chunk = textProp.GetString() ?? "";
                            fullText.Append(chunk);
                            // JSON-enkoduj chunk da \n ne razbija SSE protokol
                            var encoded = JsonSerializer.Serialize(chunk);
                            await Response.WriteAsync($"data: {encoded}\n\n");
                            await Response.Body.FlushAsync();
                        }
                }
                catch { /* preskoči malformed events */ }
            }

            // Sačuvaj u bazu
            if (fullText.Length > 0)
            {
                _db.FridgeRecipes.Add(new FridgeRecipe
                {
                    AccountId    = IsGoogleUser() ? null : GetAccountId(),
                    GoogleUserId = IsGoogleUser() ? GetGoogleUserId() : null,
                    GeneratedAt  = DateTime.Now,
                    Filter       = request.MealName,
                    RecipeJson   = fullText.ToString()
                });
                await _db.SaveChangesAsync();
            }

            await Response.WriteAsync("data: [DONE]\n\n");
            await Response.Body.FlushAsync();
        }

        private string BuildHealthNote(ChefHealthDto? h)
        {
            if (h == null) return "";
            var notes = new List<string>();
            if (h.HasDiabetes)         notes.Add("dijabetičar — izbjegavaj šećer, bijeli hljeb, bijeli pirinač");
            if (h.IsVegan)             notes.Add("vegan — bez mesa, ribe, mlijeka, jaja, meda");
            else if (h.IsVegetarian)   notes.Add("vegetarijanac — bez mesa i ribe");
            if (h.IsLactoseIntolerant) notes.Add("netolerancija na laktozu — bez mliječnih proizvoda");
            if (h.IsGlutenIntolerant)  notes.Add("netolerancija na gluten — bez pšenice, ječma, raži");
            if (!string.IsNullOrEmpty(h.Allergies)) notes.Add($"alergije: {h.Allergies}");
            if (!notes.Any()) return "";
            return $"\n⚠️ ZDRAVSTVENI PROFIL (mora biti striktno poštovano):\n{string.Join("\n", notes.Select(n => $"- {n}"))}\n";
        }

        private async Task<int> GetPurchasedChefUsesAsync()
        {
            if (IsGoogleUser())
            {
                var googleId = GetGoogleUserId();
                return await _db.UserPoints.CountAsync(p =>
                    p.GoogleUserId == googleId && p.Source == "redeem_chef");
            }
            else
            {
                var accountId = GetAccountId();
                return await _db.UserPoints.CountAsync(p =>
                    p.AccountId == accountId && p.Source == "redeem_chef");
            }
        }




        // PATCH api/fridge/{id}/quantity
        [HttpPatch("{id}/quantity")]
        public async Task<IActionResult> UpdateQuantity(int id, [FromBody] UpdateQuantityDto request)
        {
            var item = await GetUserFridgeQuery()
                .FirstOrDefaultAsync(f => f.Id == id);

            if (item == null) return NotFound();

            if (request.Quantity <= 0)
            {
                _db.UserFridges.Remove(item);
            }
            else
            {
                item.Quantity = request.Quantity;
            }

            await _db.SaveChangesAsync();
            return Ok(new { success = true, quantity = item.Quantity });
        }





        // POST api/fridge/check-edible
        [HttpPost("check-edible")]
        [AllowAnonymous]
        public async Task<IActionResult> CheckEdible([FromBody] CheckEdibleRequest request)
        {
            if (request.Nazivi == null || !request.Nazivi.Any())
                return BadRequest("Nema stavki.");

            var nazivi = request.Nazivi
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n.Trim())
                .Distinct()
                .ToList();

            // Batch: svi ReceiptItemMappings odjednom
            var mappingDict = await _db.ReceiptItemMappings
                .Include(m => m.Product)
                .Where(m => nazivi.Contains(m.ReceiptName))
                .ToDictionaryAsync(m => m.ReceiptName, m => m);

            // Batch: ProductNameVariants samo za one koji nisu u mappingima
            var unmapped = nazivi.Where(n => !mappingDict.ContainsKey(n)).ToList();
            var variantDict = await _db.ProductNameVariants
                .Include(v => v.ProductName)
                    .ThenInclude(pn => pn.Products)
                .Where(v => unmapped.Contains(v.Variant))
                .ToDictionaryAsync(v => v.Variant, v => v);

            var nonEdibleWords = await GetNonEdibleWordsAsync();

            var result = new List<object>();

            foreach (var naziv in request.Nazivi)
            {
                if (string.IsNullOrWhiteSpace(naziv)) continue;

                var naziv2 = naziv.Trim();

                // 1. Provjeri ReceiptItemMappings
                if (mappingDict.TryGetValue(naziv2, out var mapping) && mapping.Product != null)
                {
                    result.Add(new { Naziv = naziv2, IsEdible = mapping.Product.IsEdible, Source = "mapping" });
                    continue;
                }

                // 2. Provjeri ProductNameVariants
                if (variantDict.TryGetValue(naziv2, out var variant))
                {
                    var product = variant.ProductName?.Products.FirstOrDefault();
                    if (product != null)
                    {
                        result.Add(new { Naziv = naziv2, IsEdible = product.IsEdible, Source = "productname" });
                        continue;
                    }
                }

                // 3. Nije nađeno u bazi — keyword detekcija na osnovu nejestivih proizvoda
                var normalizedNaziv = StripDiacritics(naziv2);
                // Provjera fraza (podstringova) — za slučajeve poput "za usi"
                var matchedPhrase = NonEdiblePhrases.Any(p => normalizedNaziv.Contains(p));
                var nameWords = naziv2.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(w => StripDiacritics(w.Trim('.', ',', '-', '/', '(', ')')))
                    .Where(w => w.Length >= 4) // 4+ da uhvati i kratke hardcoded riječi poput "kesa"
                    .ToList();
                var isEdible = !matchedPhrase && !nameWords.Any(w => nonEdibleWords.Contains(w));
                result.Add(new { Naziv = naziv2, IsEdible = isEdible, Source = "keyword" });
            }

            return Ok(result);
        }

    }


    public class CheckEdibleRequest
    {
        public List<string> Nazivi { get; set; } = new();
    }

    public class UpdateQuantityDto
    {
        public decimal Quantity { get; set; }
    }


    public class AddToFridgeDto
    {
        public int ProductId { get; set; }
        public decimal? Quantity { get; set; }
        public string? FromQr { get; set; }
        public string? WeightType { get; set; } // Korisnik odabrao kad DB nema WeightType
    }

    public class AddFromScanDto
    {
        public string? ReceiptIic { get; set; }
        public List<FridgeScanItemDto> Items { get; set; } = new();
    }

    public class FridgeScanItemDto
    {
        public string? NazivStavke { get; set; }
        public decimal? Quantity { get; set; }
    }

    public class AddCustomItemDto
    {
        public string NazivStavke { get; set; } = null!;
        public decimal? Quantity { get; set; }
        public string? WeightType { get; set; }
    }

    public class ChefHealthDto
    {
        public bool HasDiabetes         { get; set; }
        public bool IsVegetarian        { get; set; }
        public bool IsVegan             { get; set; }
        public bool IsLactoseIntolerant { get; set; }
        public bool IsGlutenIntolerant  { get; set; }
        public string? Allergies        { get; set; }
    }

    public class CuisineAvailabilityRequest
    {
        public string? MealType { get; set; }
        public string? Dietary  { get; set; }
    }

    public class SuggestRequest
    {
        public string? MealType      { get; set; }
        public string? Cuisine       { get; set; }
        public string? Dietary       { get; set; }
        public ChefHealthDto? Health { get; set; }
    }

    public class RecipeStreamRequest
    {
        public string  MealName     { get; set; } = null!;
        public string? Cuisine      { get; set; }
        public string? Dietary      { get; set; }
        public ChefHealthDto? Health { get; set; }
    }

    public class SavePantryRequest
    {
        public List<string>? CheckedKeys { get; set; }
    }

    public class SaveRecipeRequest
    {
        public string  RecipeName { get; set; } = null!;
        public string? RecipeText { get; set; }
    }
}
