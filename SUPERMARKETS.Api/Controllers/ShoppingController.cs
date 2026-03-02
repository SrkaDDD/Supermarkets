using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ShoppingController : ControllerBase
    {
        private readonly SupermarketsContext _db;

        public ShoppingController(SupermarketsContext db)
        {
            _db = db;
        }

        // POST api/shopping/optimize
        [HttpPost("optimize")]
        public async Task<IActionResult> Optimize([FromBody] OptimizeRequest request)
        {
            if (request.ProductIds == null || !request.ProductIds.Any())
                return BadRequest("Lista proizvoda je prazna.");

            var now = DateTime.Now;

            // Uzmi sve cijene za tražene proizvode
            var prices = await _db.ProductSellerPriceHistories
                .Include(h => h.Product)
                    .ThenInclude(p => p.ProductName)
                .Include(h => h.Seller)
                .Where(h => request.ProductIds.Contains(h.ProductId))
                .ToListAsync();

            // Za svaki proizvod uzmi najnoviju cijenu po prodavnici
            var latestPrices = prices
                .GroupBy(h => new { h.ProductId, h.SellerId })
                .Select(g => g.OrderByDescending(h => h.TimeOfInsert).First())
                .ToList();

            // Grupišemo po proizvodu — za svaki proizvod lista cijena po prodavnicama
            var productPrices = latestPrices
                .GroupBy(h => h.ProductId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(h => new StorePriceItem
                    {
                        SellerId = h.SellerId,
                        SellerName = h.Seller?.Name ?? "Nepoznata",
                        ProductId = h.ProductId,
                        ProductName = h.Product?.ProductName?.DisplayName ?? "",
                        Price = h.Price
                    }).OrderBy(x => x.Price).ToList()
                );

            // OPCIJA 1: Najjeftinija cijena po proizvodu
            var cheapestPerProduct = productPrices
                .Select(kvp => kvp.Value.First())
                .ToList();

            var cheapestGrouped = cheapestPerProduct
                .GroupBy(x => x.SellerName)
                .Select(g => new StoreGroup
                {
                    SellerName = g.Key,
                    Items = g.Select(x => new StoreItem
                    {
                        ProductId = x.ProductId,
                        ProductName = x.ProductName,
                        Price = x.Price
                    }).ToList(),
                    Subtotal = g.Where(x => x.Price > 0 && x.Price < 100000).Sum(x => x.Price)
                })
                .OrderByDescending(g => g.Items.Count)
                .ToList();

            // OPCIJA 2: Minimalan broj prodavnica
            var minStoresResult = OptimizeMinStores(productPrices);

            // Ukupno ako sve u jednoj najjeftinijoj prodavnici
            var allSellers = latestPrices
                .GroupBy(h => h.SellerId)
                .Select(g => new
                {
                    SellerId = g.Key,
                    SellerName = g.First().Seller?.Name ?? "",
                    TotalPrice = request.ProductIds
                        .Sum(pid => g.Where(h => h.ProductId == pid)
                                     .OrderByDescending(h => h.TimeOfInsert)
                                     .FirstOrDefault()?.Price ?? 999999m)
                                })
                .Where(s => s.TotalPrice != 999999m)
                .OrderBy(s => s.TotalPrice)
                .ToList();

            var totalOneStore = allSellers.FirstOrDefault()?.TotalPrice ?? 0;
            var totalCheapest = cheapestPerProduct.Sum(x => x.Price);
            var totalMinStores = minStoresResult.Sum(g => g.Subtotal);

            return Ok(new
            {
                // Rezultat - najjeftiniji po proizvodu
                cheapestPerProduct = new
                {
                    stores = cheapestGrouped,
                    total = totalCheapest,
                    storeCount = cheapestGrouped.Count
                },
                // Rezultat - minimalan broj prodavnica
                minStores = new
                {
                    stores = minStoresResult,
                    total = totalMinStores,
                    storeCount = minStoresResult.Count
                },
                // Ako kupuješ sve u jednoj prodavnici
                singleStore = new
                {
                    storeName = allSellers.FirstOrDefault()?.SellerName,
                    total = totalOneStore
                },
                // Uštedina
                savingsVsSingleStore = totalOneStore - totalCheapest,
                // Proizvodi bez cijena
                missingProducts = request.ProductIds
                    .Where(pid => !productPrices.ContainsKey(pid))
                    .ToList()
            });
        }

        private List<StoreGroup> OptimizeMinStores(
            Dictionary<int, List<StorePriceItem>> productPrices)
        {
            // Greedy algoritam — svaki proizvod u prodavnicu koja već ima
            // najviše proizvoda iz liste, uz razliku u cijeni <= 15%
            var assignment = new Dictionary<int, StorePriceItem>();
            var storeCounts = new Dictionary<string, int>();

            foreach (var kvp in productPrices)
            {
                var cheapest = kvp.Value.First();
                var cheapestPrice = cheapest.Price;

                // Provjeri da li neka već odabrana prodavnica ima ovaj proizvod
                // po cijeni koja nije više od 15% skuplja
                StorePriceItem? bestOption = null;
                int bestCount = -1;

                foreach (var option in kvp.Value)
                {
                    var priceDiff = (option.Price - cheapestPrice) / cheapestPrice;
                    if (priceDiff <= 0.15m) // Max 15% skuplje
                    {
                        var count = storeCounts.GetValueOrDefault(option.SellerName, 0);
                        if (count > bestCount)
                        {
                            bestCount = count;
                            bestOption = option;
                        }
                    }
                }

                var selected = bestOption ?? cheapest;
                assignment[kvp.Key] = selected;
                storeCounts[selected.SellerName] =
                    storeCounts.GetValueOrDefault(selected.SellerName, 0) + 1;
            }

            return assignment.Values
                .GroupBy(x => x.SellerName)
                .Select(g => new StoreGroup
                {
                    SellerName = g.Key,
                    Items = g.Select(x => new StoreItem
                    {
                        ProductId = x.ProductId,
                        ProductName = x.ProductName,
                        Price = x.Price
                    }).ToList(),
                    Subtotal = g.Where(x => x.Price > 0 && x.Price < 100000).Sum(x => x.Price)
                })
                .OrderByDescending(g => g.Items.Count)
                .ToList();
        }
    }

    public class OptimizeRequest
    {
        public List<int> ProductIds { get; set; } = new();
    }

    public class StorePriceItem
    {
        public int SellerId { get; set; }
        public string SellerName { get; set; } = null!;
        public int ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public decimal Price { get; set; }
    }

    public class StoreGroup
    {
        public string SellerName { get; set; } = null!;
        public List<StoreItem> Items { get; set; } = new();
        public decimal Subtotal { get; set; }
    }

    public class StoreItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public decimal Price { get; set; }
    }
}