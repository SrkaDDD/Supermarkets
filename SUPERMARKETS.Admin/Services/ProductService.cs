using SUPERMARKETS.Admin.Data;
using SUPERMARKETS.Admin.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using SUPERMARKETS.Admin.Models.ViewModels;

namespace SUPERMARKETS.Admin.Services
{
    public class ProductService
    {
        private readonly SupermarketsContext _context;

        public ProductService(SupermarketsContext context)
        {
            _context = context;
        }

        // Riječi koje se ignorišu pri poređenju (gramaza, opisi, veznici)
        private static readonly HashSet<string> StopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "100gr", "100g", "200gr", "200g", "250gr", "250g", "300gr", "300g",
            "400gr", "400g", "500gr", "500g", "750gr", "750g", "1kg", "2kg",
            "50ml", "100ml", "150ml", "200ml", "250ml", "300ml", "400ml", "500ml",
            "750ml", "1000ml", "1l", "2l", "ml", "gr", "kg", "kom", "g", "l",
            "slajs", "slajsovano", "dopuna", "refill", "classic", "original",
            "men", "women", "and", "ili", "za", "od", "sa", "na", "u", "i", "a",
            "the", "&", "x", "+"
        };

        // Ukloni dijakritike: č→c, š→s, ž→z, ć→c, đ→d itd.
        public static string RemoveDiacritics(string text)
        {
            var map = new Dictionary<char, char>
            {
                {'č','c'},{'ć','c'},{'š','s'},{'ž','z'},{'đ','d'},
                {'Č','c'},{'Ć','c'},{'Š','s'},{'Ž','z'},{'Đ','d'},
                {'à','a'},{'á','a'},{'â','a'},{'ä','a'},{'è','e'},
                {'é','e'},{'ê','e'},{'ë','e'},{'ì','i'},{'í','i'},
                {'î','i'},{'ï','i'},{'ò','o'},{'ó','o'},{'ô','o'},
                {'ö','o'},{'ù','u'},{'ú','u'},{'û','u'},{'ü','u'},
                {'ñ','n'},{'ß','s'}
            };
            return new string(text.Select(c => map.TryGetValue(c, out var r) ? r : c).ToArray());
        }

        // Izvuci ključne riječi iz naziva (ukloni stopwords i gramazu)
        private static List<string> ExtractKeywords(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return new List<string>();

            return RemoveDiacritics(name.ToLowerInvariant())
                .Split(new[] { ' ', '-', '_', '/', '(', ')', ',', '.', '&' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length > 2 && !StopWords.Contains(w))
                // Ukloni čisto numeričke tokene (100, 500, itd.)
                .Where(w => !System.Text.RegularExpressions.Regex.IsMatch(w, @"^\d+$"))
                .ToList();
        }

        // Težina riječi prema dužini — duže riječi su specifičnije
        private static double WordWeight(string word) => word.Length switch
        {
            <= 3 => 0.5,
            <= 5 => 1.0,
            <= 7 => 1.5,
            _    => 2.0
        };

        // Izračunaj score poklapanja između dvije liste ključnih riječi
        private static double WordMatchScore(List<string> searchWords, string? candidateName)
        {
            if (string.IsNullOrWhiteSpace(candidateName)) return 0;
            var candidateWords = ExtractKeywords(candidateName);
            if (!candidateWords.Any() || !searchWords.Any()) return 0;

            double totalWeight = searchWords.Sum(WordWeight);
            double matchedWeight = 0;
            int matchCount = 0;

            foreach (var sw in searchWords)
            {
                double weight = WordWeight(sw);
                if (candidateWords.Any(cw => cw == sw))
                {
                    matchedWeight += weight;        // exact match — puna težina
                    matchCount++;
                }
                else if (candidateWords.Any(cw => cw.Contains(sw) || sw.Contains(cw)))
                {
                    matchedWeight += weight * 0.5;  // partial match — pola težine
                    matchCount++;
                }
            }

            // Minimum broj matchova prema dužini search pojma
            int minMatches = searchWords.Count switch
            {
                >= 7 => 3,
                >= 4 => 2,
                _    => 1
            };

            if (matchCount < minMatches) return 0;

            return matchedWeight / totalWeight * 100;
        }

        public async Task<List<ProductViewModel2>> GetSimilarProductsAsync(string searchName, int procenatSlicnosti)
        {
            var searchWords = ExtractKeywords(searchName);
            if (!searchWords.Any()) return new List<ProductViewModel2>();

            // Dodaj i originalne (nenormalizovane) rijeci za SQL pretragu
            var originalWords = searchName
                .ToLowerInvariant()
                .Split(new[] { ' ', '-', '_', '/', '(', ')', ',', '.', '&' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length > 2 && !StopWords.Contains(w))
                .Where(w => !System.Text.RegularExpressions.Regex.IsMatch(w, @"^\d+$"))
                .ToList();

            // Unija normalizovanih i originalnih rijeci za SQL LIKE pretragu
            var allSearchWords = searchWords.Union(originalWords, StringComparer.OrdinalIgnoreCase).ToList();

            // Dohvati kandidate iz baze — samo one koji imaju bar jednu ključnu riječ
            var candidates = GetCandidateProducts(allSearchWords);

            // Skoriraj svaki kandidat prema broju poklopljenih ključnih riječi
            var scored = candidates
                .Select(p =>
                {
                    var allNames = new[] { p.ProductName.DisplayName }
                        .Concat(p.ProductName.ProductNameVariants.Select(v => v.NormalizedVariant ?? v.Variant))
                        .ToArray();
                    double bestScore = allNames.Max(n => WordMatchScore(searchWords, n));
                    // Pokušaj i sa originalnim riječima ako je score 0
                    if (bestScore == 0)
                        bestScore = allNames.Max(n => WordMatchScore(originalWords, n));
                    return new { Product = p, Score = bestScore };
                })
                .Where(x => x.Score > 0)
                .OrderByDescending(x => x.Score)
                .Take(20)
                .Select(x => new ProductViewModel2
                {
                    Id = x.Product.Id,
                    Name = x.Product.ProductName.DisplayName ?? "Neimenovan proizvod",
                    Image = x.Product.ProductPhotos.FirstOrDefault() != null
                        ? $"data:image/png;base64,{Convert.ToBase64String(x.Product.ProductPhotos.FirstOrDefault()!.Data)}"
                        : "/images/default.jpg",
                    Description = x.Product.ProductDescriptions.FirstOrDefault()?.ShortDecription ?? "Nema opisa"
                })
                .ToList();

            return scored;
        }

        private List<Product> GetCandidateProducts(List<string> searchWords)
        {
            if (!searchWords.Any()) return new List<Product>();

            try
            {
                // Hibridni pristup:
                // 1. SQL filtrira kandidate koristeći i originalne i normalizovane oblike svake riječi
                // 2. C# precizno skorira i sortira samo filtrirane kandidate (ne sve proizvode)

                // searchWords su već normalizovani (RemoveDiacritics + lowercase via ExtractKeywords)
                // SQL: vuci samo proizvode koji sadrže barem jednu ključnu riječ
                var candidateIds = _context.ProductNames
                    .Where(pn => searchWords.Any(word =>
                        (pn.DisplayName != null && pn.DisplayName.Contains(word)) ||
                        pn.ProductNameVariants.Any(v => v.NormalizedVariant != null && v.NormalizedVariant.Contains(word))
                    ))
                    .Select(pn => pn.Id)
                    .ToList();

                if (!candidateIds.Any()) return new List<Product>();

                // Vuci samo filtrirane proizvode sa svim Include-ovima
                var candidates = _context.Products
                    .Include(p => p.ProductName)
                        .ThenInclude(pn => pn.ProductNameVariants)
                    .Include(p => p.ProductPhotos)
                    .Include(p => p.ProductDescriptions)
                    .Where(p => candidateIds.Contains(p.ProductNameId))
                    .ToList();

                // C#: precizno filtriraj s normalizacijom (pokriva dijakritike koje SQL propusti)
                var result = candidates
                    .Select(p =>
                    {
                        var allNames = new[] { p.ProductName?.DisplayName != null ? RemoveDiacritics(p.ProductName.DisplayName.ToLowerInvariant()) : null }
                            .Concat(p.ProductName?.ProductNameVariants.Select(v => v.NormalizedVariant) ?? Enumerable.Empty<string?>())
                            .Where(n => !string.IsNullOrWhiteSpace(n))
                            .ToList();

                        int matchCount = searchWords.Count(word =>
                            allNames.Any(n => n.Contains(word))
                        );

                        return new { Product = p, MatchCount = matchCount };
                    })
                    .Where(x => x.MatchCount > 0)
                    .OrderByDescending(x => x.MatchCount)
                    .Select(x => x.Product)
                    .ToList();

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                return new List<Product>();
            }
        }

        public static int LevenshteinDistance(string s1, string s2)
        {
            if (string.IsNullOrEmpty(s1)) return s2?.Length ?? 0;
            if (string.IsNullOrEmpty(s2)) return s1.Length;

            int[,] dp = new int[s1.Length + 1, s2.Length + 1];
            for (int i = 0; i <= s1.Length; i++) dp[i, 0] = i;
            for (int j = 0; j <= s2.Length; j++) dp[0, j] = j;

            for (int i = 1; i <= s1.Length; i++)
                for (int j = 1; j <= s2.Length; j++)
                {
                    int cost = (s1[i - 1] == s2[j - 1]) ? 0 : 1;
                    dp[i, j] = Math.Min(Math.Min(dp[i - 1, j] + 1, dp[i, j - 1] + 1), dp[i - 1, j - 1] + cost);
                }

            return dp[s1.Length, s2.Length];
        }

        public static double LevenshteinSimilarity(string s1, string s2)
        {
            if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2)) return 0;
            int maxLen = Math.Max(s1.Length, s2.Length);
            return (1.0 - (double)LevenshteinDistance(s1, s2) / maxLen) * 100;
        }

        public static double JaccardSimilarity(string s1, string s2)
        {
            if (string.IsNullOrWhiteSpace(s1) || string.IsNullOrWhiteSpace(s2)) return 0;
            var set1 = new HashSet<string>(s1.ToLower().Split(' '));
            var set2 = new HashSet<string>(s2.ToLower().Split(' '));
            var intersection = set1.Intersect(set2).Count();
            var union = set1.Union(set2).Count();
            return (double)intersection / union * 100;
        }
    }
}
