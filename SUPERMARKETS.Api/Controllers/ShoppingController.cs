using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;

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

        [HttpGet("sellers")]
        public async Task<IActionResult> GetSellers()
        {
            var sellers = await _db.Sellers
                .OrderBy(s => s.Name)
                .Select(s => new { s.Id, s.Name })
                .ToListAsync();
            return Ok(sellers);
        }




        [HttpGet("locations/{sellerId}")]
        public async Task<IActionResult> GetSellerLocations(
    int sellerId,
    [FromQuery] double? lat,
    [FromQuery] double? lon,
    [FromQuery] double? radiusKm)
        {
            var locations = await _db.StoreDirectory
                .Where(l => l.SellerId == sellerId && l.Latitude.HasValue && l.Longitude.HasValue)
                .ToListAsync();

            if (lat.HasValue && lon.HasValue && radiusKm.HasValue)
            {
                locations = locations
                    .Where(l => HaversineKm(lat.Value, lon.Value,
                        (double)l.Latitude!.Value,
                        (double)l.Longitude!.Value) <= radiusKm.Value)
                    .ToList();
            }

            return Ok(locations.Select(l => new
            {
                l.SellerId,
                l.SellerName,
                l.Latitude,
                l.Longitude,
                l.Address,
                l.City
            }));
        }








        [HttpPost("optimize")]
        public async Task<IActionResult> Optimize([FromBody] OptimizeRequest request)
        {
            try
            {
                if (request.ProductIds == null || !request.ProductIds.Any())
                    return BadRequest("Lista proizvoda je prazna.");

                var allLocations = await _db.StoreDirectory.ToListAsync();

                List<int>? allowedSellerIds = null;
                List<int>? allowedStoreIds = null;

                if (request.Latitude.HasValue && request.Longitude.HasValue && request.RadiusKm.HasValue)
                {
                    var lat = request.Latitude.Value;
                    var lon = request.Longitude.Value;
                    var radius = request.RadiusKm.Value;

                    var nearbyLocations = allLocations
                        .Where(l => l.Latitude.HasValue && l.Longitude.HasValue)
                        .Where(l => HaversineKm(lat, lon,
                            (double)l.Latitude!.Value,
                            (double)l.Longitude!.Value) <= radius)
                        .ToList();

                    if (!nearbyLocations.Any())
                    {
                        return Ok(new
                        {
                            noStoresInRadius = true,
                            radiusKm = radius,
                            cheapestPerProduct = (object?)null,
                            minStores = (object?)null,
                            singleStore = (object?)null,
                            savingsVsSingleStore = 0,
                            missingProducts = request.ProductIds
                        });
                    }

                    allowedSellerIds = nearbyLocations
                        .Select(l => l.SellerId)
                        .Distinct()
                        .ToList();

                    allowedStoreIds = nearbyLocations
                        .Where(l => l.StoreId.HasValue)
                        .Select(l => l.StoreId!.Value)
                        .Distinct()
                        .ToList();
                }

                if (request.SellerIds != null && request.SellerIds.Any())
                {
                    allowedSellerIds = allowedSellerIds == null
                        ? request.SellerIds
                        : allowedSellerIds.Intersect(request.SellerIds).ToList();
                }

                var pricesQuery = _db.ProductSellerPriceHistories
                    .Include(h => h.Product).ThenInclude(p => p.ProductName)
                    .Include(h => h.Seller)
                    .Where(h => request.ProductIds.Contains(h.ProductId));

                if (allowedSellerIds != null)
                {
                    pricesQuery = pricesQuery.Where(h => allowedSellerIds.Contains(h.SellerId));
                }

                var prices = await pricesQuery.ToListAsync();

                // Najnovija cijena po ProductId + SellerId + StoreId
                var latestPrices = prices
                    .GroupBy(h => new { h.ProductId, h.SellerId, h.StoreId })
                    .Select(g => g.OrderByDescending(h => h.TimeOfInsert).First())
                    .ToList();

                // Za optimizaciju: najjeftinija cijena po ProductId + SellerId
                var latestPricesPerSeller = latestPrices
                    .GroupBy(h => new { h.ProductId, h.SellerId })
                    .Select(g => g.OrderBy(h => h.Price).First())
                    .ToList();

                var productPrices = latestPricesPerSeller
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

                var cheapestPerProduct = productPrices
                    .Select(kvp => kvp.Value.First())
                    .ToList();

                var cheapestGrouped = cheapestPerProduct
                    .GroupBy(x => new { x.SellerName, x.SellerId })
                    .Select(g =>
                    {
                        var loc = GetBestLocation(allLocations, g.Key.SellerId,
                            request.Latitude, request.Longitude);
                        return new StoreGroupResult
                        {
                            SellerId = g.Key.SellerId,
                            SellerName = g.Key.SellerName,
                            Items = g.Select(x => new StoreItemResult
                            {
                                ProductId = x.ProductId,
                                ProductName = x.ProductName,
                                Price = x.Price
                            }).ToList(),
                            Subtotal = g.Where(x => x.Price > 0 && x.Price < 100000).Sum(x => x.Price),
                            Latitude = loc.lat,
                            Longitude = loc.lon,
                            Address = loc.address
                        };
                    })
                    .OrderByDescending(g => g.Items.Count)
                    .ToList();

                var minStoresResult = OptimizeMinStores(productPrices, allLocations,
                    request.Latitude, request.Longitude);

                var allSellers = latestPricesPerSeller
                    .GroupBy(h => h.SellerId)
                    .Select(g => new
                    {
                        SellerId = g.Key,
                        SellerName = g.First().Seller?.Name ?? "",
                        HasAll = request.ProductIds.All(pid => g.Any(h => h.ProductId == pid)),
                        TotalPrice = request.ProductIds
                            .Sum(pid => g.Where(h => h.ProductId == pid)
                                         .OrderBy(h => h.Price)
                                         .FirstOrDefault()?.Price ?? 0m)
                    })
                    .Where(s => s.HasAll)
                    .OrderBy(s => s.TotalPrice)
                    .ToList();

                var totalOneStore = allSellers.FirstOrDefault()?.TotalPrice ?? 0;
                var totalCheapest = cheapestPerProduct.Sum(x => x.Price);
                var totalMinStores = minStoresResult.Sum(g => g.Subtotal);

                // Ušteda: vs. najboljeg kompletnog storea ako postoji,
                // inače vs. max cijene po proizvodu (sve in-memory, bez dodatnih upita)
                decimal savings;
                string savingsBaselineName;
                if (totalOneStore > 0 && totalOneStore > totalCheapest)
                {
                    savings = totalOneStore - totalCheapest;
                    savingsBaselineName = allSellers.First().SellerName;
                }
                else
                {
                    var maxPriceTotal = productPrices.Values
                        .Select(prices => prices.Max(p => p.Price))
                        .Sum();
                    savings = maxPriceTotal - totalCheapest;
                    savingsBaselineName = "najskuplja opcija";
                }

                return Ok(new
                {
                    noStoresInRadius = false,
                    cheapestPerProduct = new { stores = cheapestGrouped, total = totalCheapest, storeCount = cheapestGrouped.Count },
                    minStores = new { stores = minStoresResult, total = totalMinStores, storeCount = minStoresResult.Count },
                    singleStore = new { storeName = allSellers.FirstOrDefault()?.SellerName, total = totalOneStore },
                    savingsVsSingleStore = Math.Max(savings, 0),
                    savingsBaselineName,
                    missingProducts = request.ProductIds.Where(pid => !productPrices.ContainsKey(pid)).ToList()
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new { error = "Greška pri optimizaciji." });
            }
        }

        private (double? lat, double? lon, string? address) GetBestLocation(
    List<StoreDirectoryView> locations, int sellerId,
    double? userLat = null, double? userLon = null)
        {
            var sellerLocs = locations
                .Where(l => l.SellerId == sellerId && l.Latitude.HasValue && l.Longitude.HasValue)
                .ToList();

            if (userLat.HasValue && userLon.HasValue)
            {
                var sorted = sellerLocs
                    .OrderBy(l => HaversineKm(userLat.Value, userLon.Value,
                        (double)l.Latitude!.Value, (double)l.Longitude!.Value))
                    .ToList();

                var best = sorted.FirstOrDefault();
                return ((double?)best?.Latitude, (double?)best?.Longitude, best?.Address);
            }

            var loc = sellerLocs.FirstOrDefault();
            if (loc == null) return (null, null, null);
            return ((double?)loc.Latitude, (double?)loc.Longitude, loc.Address);
        }

        private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371;
            var dLat = ToRad(lat2 - lat1);
            var dLon = ToRad(lon2 - lon1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        private static double ToRad(double deg) => deg * Math.PI / 180;

        private List<StoreGroupResult> OptimizeMinStores(
            Dictionary<int, List<StorePriceItem>> productPrices,
            List<StoreDirectoryView> allLocations,
            double? userLat = null, double? userLon = null)
        {
            var assignment = new Dictionary<int, StorePriceItem>();
            var storeCounts = new Dictionary<string, int>();

            foreach (var kvp in productPrices)
            {
                var cheapest = kvp.Value.First();
                StorePriceItem? bestOption = null;
                int bestCount = -1;

                foreach (var option in kvp.Value)
                {
                    var priceDiff = cheapest.Price > 0
                        ? (option.Price - cheapest.Price) / cheapest.Price
                        : 0m;
                    if (priceDiff <= 0.15m)
                    {
                        var count = storeCounts.GetValueOrDefault(option.SellerName, 0);
                        if (count > bestCount) { bestCount = count; bestOption = option; }
                    }
                }

                var selected = bestOption ?? cheapest;
                assignment[kvp.Key] = selected;
                storeCounts[selected.SellerName] = storeCounts.GetValueOrDefault(selected.SellerName, 0) + 1;
            }

            return assignment.Values
                .GroupBy(x => new { x.SellerName, x.SellerId })
                .Select(g =>
                {
                    var loc = GetBestLocation(allLocations, g.Key.SellerId, userLat, userLon);
                    return new StoreGroupResult
                    {
                        SellerId = g.Key.SellerId,
                        SellerName = g.Key.SellerName,
                        Items = g.Select(x => new StoreItemResult
                        {
                            ProductId = x.ProductId,
                            ProductName = x.ProductName,
                            Price = x.Price
                        }).ToList(),
                        Subtotal = g.Where(x => x.Price > 0 && x.Price < 100000).Sum(x => x.Price),
                        Latitude = loc.lat,
                        Longitude = loc.lon,
                        Address = loc.address
                    };
                })
                .OrderByDescending(g => g.Items.Count)
                .ToList();
        }

        [HttpGet("alternatives")]
        public async Task<IActionResult> GetAlternatives([FromQuery] List<int> productIds)
        {
            // Load source product info: NaMjeru + packaging weight for price-per-unit comparison
            var sourceProducts = await _db.Products
                .Where(p => productIds.Contains(p.Id))
                .Select(p => new {
                    p.Id,
                    p.NaMjeru,
                    PackageWeight = (decimal?)p.Packaging!.TotalWeight
                })
                .ToListAsync();
            var sourceNaMjeruMap = sourceProducts.ToDictionary(p => p.Id, p => p.NaMjeru ?? false);
            var sourcePackageWeightMap = sourceProducts.ToDictionary(p => p.Id, p => p.PackageWeight);

            // Load source product min prices for per-unit comparison
            var sourcePrices = await _db.ProductSellerPriceHistories
                .Where(h => productIds.Contains(h.ProductId))
                .GroupBy(h => h.ProductId)
                .Select(g => new { ProductId = g.Key, MinPrice = g.Min(h => h.Price) })
                .ToListAsync();
            var sourcePriceMap = sourcePrices.ToDictionary(p => p.ProductId, p => (decimal?)p.MinPrice);

            var direct = await _db.SimilarProducts
                .Where(s => productIds.Contains(s.ProductId))
                .Select(s => new { s.ProductId, AltId = s.SimilarProductId, s.SimilarityOcjena })
                .ToListAsync();

            var reverse = await _db.SimilarProducts
                .Where(s => productIds.Contains(s.SimilarProductId))
                .Select(s => new { ProductId = s.SimilarProductId, AltId = s.ProductId, s.SimilarityOcjena })
                .ToListAsync();

            var allRelatedIds = direct.Select(d => d.AltId)
                .Union(reverse.Select(r => r.AltId))
                .Distinct()
                .ToList();

            var throughCommon = await _db.SimilarProducts
                .Where(s => allRelatedIds.Contains(s.SimilarProductId)
                         && !productIds.Contains(s.ProductId))
                .Select(s => new { s.ProductId, AltId = s.SimilarProductId, s.SimilarityOcjena })
                .ToListAsync();

            var allPairs = direct.Union(reverse).Union(throughCommon).ToList();

            var altProductIds = allPairs.Select(p => p.AltId)
                .Union(throughCommon.Select(p => p.ProductId))
                .Distinct()
                .Except(productIds)
                .ToList();

            var altProducts = await _db.Products
                .Include(p => p.ProductName)
                .Include(p => p.ProductSellerPriceHistories)
                .Include(p => p.Packaging)
                .Where(p => altProductIds.Contains(p.Id))
                .ToListAsync();

            var altPhotoMap = (await _db.ProductPhotos
                .Where(ph => altProductIds.Contains(ph.ProductId))
                .Select(ph => new { ph.ProductId, ph.Name, ph.Featured })
                .ToListAsync())
                .GroupBy(ph => ph.ProductId)
                .ToDictionary(g => g.Key,
                    g => g.FirstOrDefault(x => x.Featured == true) ?? g.FirstOrDefault());

            var altProductMap = altProducts.ToDictionary(p => p.Id);
            var result = new Dictionary<int, object>();

            foreach (var productId in productIds)
            {
                var altIds = allPairs
                    .Where(p => p.ProductId == productId)
                    .Select(p => new { p.AltId, p.SimilarityOcjena })
                    .DistinctBy(p => p.AltId)
                    .ToList();

                var sharedAltIds = direct
                    .Where(d => d.ProductId == productId)
                    .Select(d => d.AltId)
                    .ToList();

                var throughCommonForThis = allPairs
                    .Where(p => sharedAltIds.Contains(p.AltId) && p.ProductId != productId)
                    .Select(p => new { AltId = p.ProductId, p.SimilarityOcjena })
                    .ToList();

                altIds = altIds.Union(throughCommonForThis)
                    .DistinctBy(p => p.AltId)
                    .ToList();

                var sourceNaMjeru = sourceNaMjeruMap.TryGetValue(productId, out var nm) ? nm : false;
                var sourcePackageWeight = sourcePackageWeightMap.TryGetValue(productId, out var sw) ? sw : null;
                var sourceMinPrice = sourcePriceMap.TryGetValue(productId, out var sp) ? sp : null;

                // Price per 1000g/ml: for by-weight products the price IS per kg; for packaged, compute it
                decimal? sourcePricePer1000 = sourceNaMjeru
                    ? sourceMinPrice
                    : (sourceMinPrice.HasValue && sourcePackageWeight.HasValue && sourcePackageWeight > 0)
                        ? sourceMinPrice.Value / sourcePackageWeight.Value * 1000m
                        : null;

                var alternatives = altIds
                    .Where(a => altProductMap.ContainsKey(a.AltId)
                             && (altProductMap[a.AltId].NaMjeru ?? false) == sourceNaMjeru)
                    .Select(a =>
                    {
                        var altProduct = altProductMap[a.AltId];
                        var lowestPrice = altProduct.ProductSellerPriceHistories
                            .GroupBy(h => h.SellerId)
                            .Select(gh => gh.OrderByDescending(h => h.TimeOfInsert).First())
                            .OrderBy(h => h.Price)
                            .FirstOrDefault();

                        altPhotoMap.TryGetValue(altProduct.Id, out var photo);

                        var altPackageWeight = altProduct.Packaging?.TotalWeight;
                        decimal? altPricePer1000 = sourceNaMjeru
                            ? lowestPrice?.Price
                            : (lowestPrice?.Price != null && altPackageWeight.HasValue && altPackageWeight > 0)
                                ? lowestPrice.Price / altPackageWeight.Value * 1000m
                                : null;

                        return new
                        {
                            ProductId = altProduct.Id,
                            Name = altProduct.ProductName?.DisplayName,
                            Photo = photo?.Name,
                            Price = lowestPrice?.Price,
                            NaMjeru = altProduct.NaMjeru ?? false,
                            PricePer1000 = altPricePer1000.HasValue ? Math.Round(altPricePer1000.Value, 2) : (decimal?)null,
                            PackageUnit = altProduct.Packaging?.TypeOfWeight,
                            SimilarityOcjena = a.SimilarityOcjena,
                            _sourcePricePer1000 = sourcePricePer1000
                        };
                    })
                    .Where(a => a.Price.HasValue
                             && (a._sourcePricePer1000 == null || a.PricePer1000 == null
                                 || a.PricePer1000 < a._sourcePricePer1000))
                    .Select(a => new
                    {
                        a.ProductId, a.Name, a.Photo, a.Price,
                        a.NaMjeru, a.PricePer1000, a.PackageUnit, a.SimilarityOcjena
                    })
                    .OrderByDescending(a => a.SimilarityOcjena)
                    .ThenBy(a => a.PricePer1000 ?? a.Price)
                    .Take(7)
                    .ToList();

                if (alternatives.Any())
                    result[productId] = alternatives;
            }

            return Ok(result);
        }
    }
}
