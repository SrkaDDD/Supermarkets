using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Api.Services;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;
using System.Text.RegularExpressions;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/admin")]
    public class AdminController : ControllerBase
    {
        private readonly IngredientTaxonomyService _taxonomy;
        private readonly SupermarketsContext _db;

        public AdminController(IngredientTaxonomyService taxonomy, SupermarketsContext db)
        {
            _taxonomy = taxonomy;
            _db       = db;
        }

        /// <summary>
        /// Jednom poziva Sonnet da kreira taksonomiju sastojaka.
        /// Pozovi samo kad je IngredientGroup tabela prazna.
        /// </summary>
        [HttpPost("build-taxonomy")]
        public async Task<IActionResult> BuildTaxonomy()
        {
            var log = await _taxonomy.BuildTaxonomyAsync();
            return Ok(new { log });
        }

        /// <summary>
        /// Popunjava SimilarProducts tabelu algoritmom sličnosti naziva, gramaže i proizvođača.
        /// Radi u memoriji nad svim aktivnim proizvodima, grupiranim po kategoriji.
        /// </summary>
        [HttpPost("similarities/populate")]
        public async Task<IActionResult> PopulateSimilarities([FromQuery] int minScore = 3)
        {
            // 1. Učitaj sve aktivne proizvode
            var products = await _db.Products
                .Where(p => p.Status == true)
                .Select(p => new ProdData
                {
                    Id           = p.Id,
                    Name         = p.ProductName != null ? p.ProductName.DisplayName ?? "" : "",
                    CategoryId   = p.CategoryId,
                    ManufId      = p.ManufacturerId,
                    Weight       = p.Packaging != null ? p.Packaging.Weight : (decimal?)null,
                    WeightType   = p.Packaging != null ? p.Packaging.TypeOfWeight : null
                })
                .ToListAsync();

            // 2. Predprocesiraj tokene
            foreach (var p in products)
                p.Tokens = Tokenize(p.Name);

            // 3. Grupiši po kategoriji, generiši parove
            var pairs = new Dictionary<(int, int), decimal>(); // (min,max) → score

            foreach (var group in products.GroupBy(p => p.CategoryId))
            {
                var items = group.ToList();
                if (items.Count < 2) continue;

                for (int i = 0; i < items.Count; i++)
                {
                    for (int j = i + 1; j < items.Count; j++)
                    {
                        var a = items[i];
                        var b = items[j];
                        var score = Score(a, b);
                        if (score >= minScore)
                        {
                            var key = (Math.Min(a.Id, b.Id), Math.Max(a.Id, b.Id));
                            if (!pairs.ContainsKey(key) || pairs[key] < score)
                                pairs[key] = score;
                        }
                    }
                }
            }

            // 4. Tranzitivni parovi (samo za score >= 6)
            var prodById = products.ToDictionary(p => p.Id);
            var directHighScore = pairs.Where(kv => kv.Value >= 6)
                                       .SelectMany(kv => new[]
                                       {
                                           (kv.Key.Item1, kv.Key.Item2, kv.Value),
                                           (kv.Key.Item2, kv.Key.Item1, kv.Value)
                                       })
                                       .GroupBy(x => x.Item1)
                                       .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var (src, neighbors) in directHighScore)
            {
                foreach (var (_, mid, scoreAM) in neighbors)
                {
                    if (!directHighScore.TryGetValue(mid, out var midNeighbors)) continue;
                    foreach (var (_, dst, scoreMD) in midNeighbors)
                    {
                        if (dst == src) continue;
                        var transitiveScore = Math.Min(scoreAM, scoreMD) - 1; // jedan rang niže
                        if (transitiveScore < minScore) continue;
                        var key = (Math.Min(src, dst), Math.Max(src, dst));
                        if (!pairs.ContainsKey(key))
                            pairs[key] = transitiveScore;
                    }
                }
            }

            // 5. Briši stare i ubaci nove
            await _db.Database.ExecuteSqlRawAsync("DELETE FROM SimilarProducts");

            var toInsert = new List<SimilarProduct>(pairs.Count * 2);
            foreach (var kv in pairs)
            {
                toInsert.Add(new SimilarProduct { ProductId = kv.Key.Item1, SimilarProductId = kv.Key.Item2, SimilarityOcjena = kv.Value });
                toInsert.Add(new SimilarProduct { ProductId = kv.Key.Item2, SimilarProductId = kv.Key.Item1, SimilarityOcjena = kv.Value });
            }

            await _db.SimilarProducts.AddRangeAsync(toInsert);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                directPairs     = pairs.Count,
                totalRows       = toInsert.Count,
                minScoreUsed    = minScore
            });
        }

        // ── Helpers ─────────────────────────────────────────────────────────────

        private static readonly HashSet<string> _stopTokens = new(StringComparer.OrdinalIgnoreCase)
        {
            "g","ml","kg","l","kom","pcs","kos","x","i","i","a","u","za","sa","od","do","na","pak","plus"
        };
        private static readonly Regex _weightToken  = new(@"^\d+[\.,]?\d*\s*(g|ml|kg|l|kom|pcs|kos)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex _pureNumber   = new(@"^\d+[\.,]?\d*$", RegexOptions.Compiled);
        private static readonly Regex _nonAlphaNum  = new(@"[^\w\s]", RegexOptions.Compiled);

        private static HashSet<string> Tokenize(string name)
        {
            var clean = _nonAlphaNum.Replace(name.ToLowerInvariant(), " ");
            return clean.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .Where(t => t.Length > 1 && !_stopTokens.Contains(t) &&
                                    !_weightToken.IsMatch(t) && !_pureNumber.IsMatch(t))
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        private static double Jaccard(HashSet<string> a, HashSet<string> b)
        {
            if (a.Count == 0 && b.Count == 0) return 0;
            var inter = a.Count(x => b.Contains(x));
            var union = a.Count + b.Count - inter;
            return union == 0 ? 0 : (double)inter / union;
        }

        private static decimal Score(ProdData a, ProdData b)
        {
            var sim = Jaccard(a.Tokens, b.Tokens);

            bool sameMan = a.ManufId.HasValue && b.ManufId.HasValue && a.ManufId == b.ManufId;

            bool sameWeight = a.Weight.HasValue && b.Weight.HasValue &&
                              !string.IsNullOrEmpty(a.WeightType) && a.WeightType == b.WeightType &&
                              a.Weight > 0 && b.Weight > 0 &&
                              Math.Abs(a.Weight.Value - b.Weight.Value) / Math.Max(a.Weight.Value, b.Weight.Value) < 0.05m;

            if (sim >= 0.75)
                return (sameMan, sameWeight) switch
                {
                    (true,  true)  => 10,
                    (true,  false) => 9,
                    (false, true)  => 8,
                    _              => 7
                };

            if (sim >= 0.40)
                return (sameMan, sameWeight) switch
                {
                    (true,  true)  => 6,
                    (true,  false) => 5,
                    (false, true)  => 4,
                    _              => 3
                };

            return 2; // ispod praga — ne upisuje se
        }

        private class ProdData
        {
            public int Id          { get; set; }
            public string Name     { get; set; } = "";
            public int CategoryId  { get; set; }
            public int? ManufId    { get; set; }
            public decimal? Weight { get; set; }
            public string? WeightType { get; set; }
            public HashSet<string> Tokens { get; set; } = new();
        }

        /// <summary>
        /// Retroaktivno mapira sve fridge stavke koje nemaju IngredientGroupId.
        /// Koristi semaphore (max 3 paralelna poziva Sonnetu) da ne prekorači rate limit.
        /// </summary>
        [HttpPost("map-fridge-groups")]
        public async Task<IActionResult> MapFridgeGroups()
        {
            var unmapped = await _db.UserFridges
                .Where(f => f.IngredientGroupId == null)
                .Select(f => new {
                    f.Id,
                    Name = f.NazivStavke != null ? f.NazivStavke
                         : f.Product != null && f.Product.ProductName != null ? f.Product.ProductName.Name1
                         : null
                })
                .ToListAsync();

            if (!unmapped.Any())
                return Ok(new { message = "Sve stavke su već mapirane.", mapped = 0 });

            // Učitaj leaf listu JEDNOM za sve stavke
            var leafCache = await _taxonomy.BuildLeafCacheAsync();
            if (leafCache == null)
                return BadRequest(new { message = "Nema IngredientGroups u bazi. Pokreni build-taxonomy prvo." });

            int mapped = 0;

            // Sekvencijalno — izbjegava rate limit
            foreach (var item in unmapped)
            {
                var name = item.Name ?? "";
                if (string.IsNullOrWhiteSpace(name)) continue;

                try
                {
                    var groupId = await _taxonomy.MapProductToGroupAsync(name, leafCache);
                    if (groupId.HasValue)
                    {
                        var fi = await _db.UserFridges.FindAsync(item.Id);
                        if (fi != null)
                        {
                            fi.IngredientGroupId = groupId;
                            await _db.SaveChangesAsync();
                            mapped++;
                        }
                    }
                }
                catch { }
            }

            return Ok(new { message = $"Mapirano {mapped}/{unmapped.Count} stavki.", mapped, total = unmapped.Count });
        }
    }
}
