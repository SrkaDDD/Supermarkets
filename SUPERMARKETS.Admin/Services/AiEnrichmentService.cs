using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Admin.Data;

namespace SUPERMARKETS.Admin.Services
{
    public class AiEnrichmentResult
    {
        public string? ShortDescription { get; set; }
        public string? LongDescription { get; set; }
        public string? Manufacturer { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? Error { get; set; }
    }

    public class AiEnrichmentService
    {
        private readonly IConfiguration _config;
        private readonly SupermarketsContext _db;
        private readonly IHttpClientFactory _httpFactory;

        public AiEnrichmentService(IConfiguration config,
                                   SupermarketsContext db,
                                   IHttpClientFactory httpFactory)
        {
            _config = config;
            _db = db;
            _httpFactory = httpFactory;
        }

        public async Task<AiEnrichmentResult> EnrichAsync(string productName)
        {
            var result = new AiEnrichmentResult();
            try
            {
                var categories = await _db.ProductCategories.ToListAsync();
                // Kreiraj Dictionary za brzo pretraživanje: lowercase_name -> original_name
                var manufacturerDict = (await _db.ProductManufacturers.ToListAsync())
                    .Where(m => m.Name != null)
                    .ToDictionary(m => m.Name!.ToLowerInvariant(), m => m.Name!);

                var categoryList = string.Join(", ", categories.Select(c => $"{c.Id}:{c.Name}"));

                await EnrichWithClaudeAsync(productName, categoryList, manufacturerDict, result);
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
            }
            return result;
        }

        private async Task EnrichWithClaudeAsync(string productName,
                                                  string categoryList,
                                                  Dictionary<string, string> manufacturerDict,
                                                  AiEnrichmentResult result)
        {
            var apiKey = _config["Anthropic:ApiKey"] ?? _config["ApiKeys:AnthropicApiKey"];
            if (string.IsNullOrEmpty(apiKey)) return;

            var prompt =
                "Ti si asistent za popunjavanje podataka o prehrambenim i neprehrambenim proizvodima " +
                "za montenegrinski market za poređenje cijena.\n\n" +
                "Naziv proizvoda: \"" + productName + "\"\n\n" +
                "Na osnovu svog znanja o ovom proizvodu, vrati SAMO JSON objekat bez ikakvog dodatnog teksta, bez markdown backtick-a:\n" +
                "{\n" +
                "  \"short_description\": \"kratak opis do 150 znakova na bosanskom/srpskom jeziku\",\n" +
                "  \"long_description\": \"detaljan opis do 400 znakova na bosanskom/srpskom jeziku\",\n" +
                "  \"manufacturer\": \"Samo kratko ime kompanije ili brenda (npr. Kent, Jaffa, Vindija) — NE cijelu rečenicu.\",\n" +
                "  \"category_id\": 0,\n" +
                "  \"category_name\": \"naziv kategorije\"\n" +
                "}\n\n" +
                "Dostupne kategorije (format Id:Naziv):\n" + categoryList + "\n\n" +
                "Napomena: category_id mora biti broj (integer) iz liste kategorija.";

            var requestBody = new
            {
                model = "claude-sonnet-4-20250514",
                max_tokens = 1000,
                messages = new[]
                {
                    new { role = "user", content = prompt }
                }
            };

            var client = _httpFactory.CreateClient();
            client.DefaultRequestHeaders.Add("x-api-key", apiKey);
            client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

            var response = await client.PostAsync(
                "https://api.anthropic.com/v1/messages",
                new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json")
            );

            if (!response.IsSuccessStatusCode)
            {
                var errBody = await response.Content.ReadAsStringAsync();
                result.Error = $"API greška {(int)response.StatusCode}: {errBody}";
                return;
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseJson);

            // Bez web_search tool Claude vraća jednostavan text blok
            var text = doc.RootElement
                .GetProperty("content")[0]
                .GetProperty("text")
                .GetString() ?? "";

            try
            {
                text = text.Trim();
                // Ukloni markdown backticks ako postoje
                if (text.StartsWith("```")) text = text.Split('\n', 2)[1];
                if (text.EndsWith("```")) text = text[..^3];
                text = text.Trim();

                // Izvuci samo JSON objekat ako ima teksta oko njega
                var start = text.IndexOf('{');
                var end = text.LastIndexOf('}');
                if (start >= 0 && end > start) text = text[start..(end + 1)];

                // Ukloni trailing commas prije } i ] (čest Claude problem)
                text = System.Text.RegularExpressions.Regex.Replace(text, @",\s*([}\]])", "$1");

                using var parsed = JsonDocument.Parse(text.Trim());
                var root = parsed.RootElement;

                result.ShortDescription = StripCiteTags(root.TryGetProperty("short_description", out var sd) ? sd.GetString() : null);
                result.LongDescription = StripCiteTags(root.TryGetProperty("long_description", out var ld) ? ld.GetString() : null);

                var manufacturerName = StripCiteTags(root.TryGetProperty("manufacturer", out var mf) ? mf.GetString() : null);
                result.Manufacturer = manufacturerName;
                // Pokušaj pronaći proizvođača u bazi (case-insensitive)
                if (!string.IsNullOrEmpty(manufacturerName))
                {
                    var key = manufacturerName.ToLowerInvariant();
                    // 1. Tačno poklapanje
                    if (manufacturerDict.TryGetValue(key, out var exactMatch))
                    {
                        result.Manufacturer = exactMatch;
                    }
                    // 2. Baza sadrži AI ime
                    else if (manufacturerDict.Keys.FirstOrDefault(k => k.Contains(key)) is string containsKey)
                    {
                        result.Manufacturer = manufacturerDict[containsKey];
                    }
                    // 3. AI ime sadrži naziv iz baze
                    else if (manufacturerDict.Keys.FirstOrDefault(k => key.Contains(k)) is string partialKey)
                    {
                        result.Manufacturer = manufacturerDict[partialKey];
                    }
                    // 4. Nema u bazi — ostavi AI ime (korisnik će kreirati novog)
                }
                result.CategoryName = StripCiteTags(root.TryGetProperty("category_name", out var cn) ? cn.GetString() : null);

                if (root.TryGetProperty("category_id", out var cid))
                    result.CategoryId = cid.TryGetInt32(out var cidVal) ? cidVal : null;

            }
            catch
            {
                // Claude nije vratio validan JSON — tiho nastavi
            }
        }




        // Uklanja <cite index="...">...</cite> tagove, ostavlja samo tekst
        private static string StripCiteTags(string? input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            return System.Text.RegularExpressions.Regex.Replace(input, @"</?cite[^>]*>", "").Trim();
        }

    }
}