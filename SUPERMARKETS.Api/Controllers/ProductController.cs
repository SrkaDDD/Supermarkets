using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SUPERMARKETS.Infrastructure.Data;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductController : ControllerBase
    {
        private readonly SupermarketsContext _db;
        private readonly IMemoryCache _cache;

        public ProductController(SupermarketsContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        // GET api/product?page=1&pageSize=24&categoryId=1&sort=0&minDiscount=10&maxDiscount=20
        [HttpGet]
        [OutputCache(PolicyName = "products")]
        public async Task<IActionResult> GetProducts(
            int page = 1,
            int pageSize = 24,
            int? categoryId = null,
            int sort = 0,
            int? minDiscount = null,
            int? maxDiscount = null)
        {
            pageSize = Math.Clamp(pageSize, 1, 100);
            page = Math.Max(page, 1);

            var query = _db.Products
                .Include(p => p.ProductName)
                .Include(p => p.Packaging)
                .Include(p => p.Category)
                    .ThenInclude(c => c!.Parent)
                .Include(p => p.ProductSellerPriceHistories)
                .Where(p => p.Status == true)
                .AsQueryable();

            // Filter po kategoriji
            if (categoryId.HasValue)
            {
                var categoryIds = await GetCategoryIdsRecursive(categoryId.Value);
                query = query.Where(p => categoryIds.Contains(p.CategoryId));
            }

            // Sortiranje
            query = sort switch
            {
                1 => query.OrderBy(p => p.ProductSellerPriceHistories
                    .OrderByDescending(h => h.TimeOfInsert)
                    .Select(h => h.Price).FirstOrDefault()),
                2 => query.OrderByDescending(p => p.ProductSellerPriceHistories
                    .OrderByDescending(h => h.TimeOfInsert)
                    .Select(h => h.Price).FirstOrDefault()),
                3 => query.OrderBy(p => p.ProductName.DisplayName),
                4 => query.OrderByDescending(p => p.ProductName.DisplayName),
                _ => query.OrderByDescending(p => p.ProductSellerPriceHistories
                    .OrderByDescending(h => h.TimeOfInsert)
                    .Select(h => h.TimeOfInsert).FirstOrDefault())
            };

            // Filter po popustu — direktno u SQL query
            if (minDiscount.HasValue || maxDiscount.HasValue)
            {
                var min = (double)(minDiscount ?? 0);
                var max = maxDiscount.HasValue ? (double)maxDiscount.Value : 100.0;

                query = query.Where(p =>
                    p.LowestDiscountPercent.HasValue &&
                    (double)p.LowestDiscountPercent.Value >= min &&
                    (!maxDiscount.HasValue || (double)p.LowestDiscountPercent.Value < max)
                );
            }

            var total = await query.CountAsync();

            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Samo Name i Featured — bez binary DataMobile/DataWeb
            var productIds = products.Select(p => p.Id).ToList();
            var photoMap = (await _db.ProductPhotos
                .Where(ph => productIds.Contains(ph.ProductId))
                .Select(ph => new { ph.ProductId, ph.Name, ph.Featured })
                .ToListAsync())
                .GroupBy(ph => ph.ProductId)
                .ToDictionary(g => g.Key,
                    g => g.FirstOrDefault(x => x.Featured == true) ?? g.FirstOrDefault());

            var result = products.Select(p =>
            {
                var prices = p.ProductSellerPriceHistories
                    .GroupBy(h => h.SellerId)
                    .Select(g =>
                    {
                        var latest = g.OrderByDescending(h => h.TimeOfInsert).First();
                        return new
                        {
                            SellerId = g.Key,
                            latest.Price,
                            latest.RegularPrice
                        };
                    })
                    .OrderBy(x => x.Price)
                    .Take(3)
                    .ToList();

                var lowestPrice = prices.FirstOrDefault();
                photoMap.TryGetValue(p.Id, out var photo);

                return new
                {
                    p.Id,
                    Name = p.ProductName?.DisplayName,
                    Category = p.Category?.Name,
                    p.CategoryId,
                    NaMjeru = p.NaMjeru ?? false,
                    Photo = photo?.Name,
                    Price = lowestPrice?.Price,
                    RegularPrice = lowestPrice?.RegularPrice,
                    Weight = p.Packaging?.Weight,
                    WeightType = p.Packaging?.TypeOfWeight,
                    NumberInPackaging = p.Packaging?.NumberOfProductsInPackaging,
                    TypeOfPackaging = p.Packaging?.TypeOfPackaging,
                    Prices = prices,
                    IsAgeRestricted = (p.Category?.IsAgeRestricted ?? false) ||
                                      (p.Category?.Parent?.IsAgeRestricted ?? false)
                };
            });

            return Ok(new
            {
                total,
                page,
                pageSize,
                totalPages = (int)Math.Ceiling((double)total / pageSize),
                data = result
            });
        }

        // GET api/product/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetProduct(int id)
        {
            var product = await _db.Products
                .Include(p => p.ProductName)
                .Include(p => p.ProductPhotos)
                .Include(p => p.Packaging)
                .Include(p => p.Category)
                .Include(p => p.Manufacturer)
                .Include(p => p.ProductDescriptions)
                .Include(p => p.ProductSellerPriceHistories)
                    .ThenInclude(h => h.Seller)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
                return NotFound();

            var prices = product.ProductSellerPriceHistories
                .GroupBy(h => h.SellerId)
                .Select(g =>
                {
                    var latest = g.OrderByDescending(h => h.TimeOfInsert).First();
                    return new
                    {
                        SellerId = g.Key,
                        SellerName = latest.Seller?.Name,
                        latest.Price,
                        latest.RegularPrice,
                        latest.SellerReportDropPercentage,
                        latest.StartPriceValidity,
                        latest.EndPriceValidity,
                        latest.TimeOfInsert
                    };
                })
                .OrderBy(p => p.Price)
                .ToList();

            return Ok(new
            {
                product.Id,
                Name = product.ProductName?.DisplayName,
                Category = product.Category?.Name,
                product.CategoryId,
                NaMjeru = product.NaMjeru ?? false,
                Manufacturer = product.Manufacturer?.Name,
                Photos = product.ProductPhotos.Select(ph => new
                {
                    ph.Name,
                    ph.Featured
                }),
                Weight = product.Packaging?.Weight,
                WeightType = product.Packaging?.TypeOfWeight,
                Description = product.ProductDescriptions
                    .FirstOrDefault()?.ShortDecription,
                Prices = prices
            });
        }

        // GET api/product/search?q=mlijeko&sort=0&page=1
        [HttpGet("search")]
        [OutputCache(PolicyName = "search")]
        public async Task<IActionResult> Search(
            string q,
            int sort = 0,
            int page = 1,
            int pageSize = 24)
        {
            if (string.IsNullOrWhiteSpace(q))
                return BadRequest("Unesite pojam za pretragu.");

            pageSize = Math.Clamp(pageSize, 1, 100);
            page = Math.Max(page, 1);

            var searchTerm = q.ToLower().Trim();

            var matchingProductNameIds = await _db.ProductNameVariants
                .Where(v => v.Variant.ToLower().Contains(searchTerm))
                .Select(v => v.ProductNameId)
                .Distinct()
                .ToListAsync();

            var query = _db.Products
                .Include(p => p.ProductName)
                .Include(p => p.Packaging)
                .Include(p => p.Category)
                    .ThenInclude(c => c!.Parent)
                .Include(p => p.ProductSellerPriceHistories)
                .Where(p => p.Status == true && (
                    p.ProductName.DisplayName.ToLower().Contains(searchTerm) ||
                    matchingProductNameIds.Contains(p.ProductNameId)
                ));

            var total = await query.CountAsync();

            var searchProducts = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var searchProductIds = searchProducts.Select(p => p.Id).ToList();
            var searchPhotoMap = (await _db.ProductPhotos
                .Where(ph => searchProductIds.Contains(ph.ProductId))
                .Select(ph => new { ph.ProductId, ph.Name, ph.Featured })
                .ToListAsync())
                .GroupBy(ph => ph.ProductId)
                .ToDictionary(g => g.Key,
                    g => g.FirstOrDefault(x => x.Featured == true) ?? g.FirstOrDefault());

            var result = searchProducts.Select(p =>
                {
                    var prices = p.ProductSellerPriceHistories
                        .GroupBy(h => h.SellerId)
                        .Select(g =>
                        {
                            var latest = g.OrderByDescending(h => h.TimeOfInsert).First();
                            return new
                            {
                                SellerId = g.Key,
                                latest.Price,
                                latest.RegularPrice
                            };
                        })
                        .OrderBy(x => x.Price)
                        .Take(3)
                        .ToList();

                    var lowestPrice = prices.FirstOrDefault();
                    searchPhotoMap.TryGetValue(p.Id, out var photo);

                    return new
                    {
                        p.Id,
                        Name = p.ProductName?.DisplayName,
                        NaMjeru = p.NaMjeru ?? false,
                        Photo = photo?.Name,
                        Price = lowestPrice?.Price,
                        RegularPrice = lowestPrice?.RegularPrice,
                        Weight = p.Packaging?.Weight,
                        WeightType = p.Packaging?.TypeOfWeight,
                        NumberInPackaging = p.Packaging?.NumberOfProductsInPackaging,
                        TypeOfPackaging = p.Packaging?.TypeOfPackaging,
                        Prices = prices,
                        IsAgeRestricted = (p.Category?.IsAgeRestricted ?? false) ||
                                          (p.Category?.Parent?.IsAgeRestricted ?? false)
                    };
                });

            return Ok(new
            {
                total,
                page,
                pageSize,
                totalPages = (int)Math.Ceiling((double)total / pageSize),
                data = result
            });
        }

        // GET api/product/fridge-search?q=jaja  (lightweight, za dodavanje u frižider)
        [HttpGet("fridge-search")]
        public async Task<IActionResult> FridgeSearch([FromQuery] string q)
        {
            if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
                return Ok(new List<object>());

            var searchTerm = q.ToLower().Trim();

            var matchingProductNameIds = await _db.ProductNameVariants
                .Where(v => v.Variant.ToLower().Contains(searchTerm))
                .Select(v => v.ProductNameId)
                .Distinct()
                .ToListAsync();

            var results = await _db.Products
                .Include(p => p.ProductName)
                .Include(p => p.Packaging)
                .Where(p => p.Status == true && (
                    p.ProductName.DisplayName.ToLower().Contains(searchTerm) ||
                    matchingProductNameIds.Contains(p.ProductNameId)
                ))
                .OrderBy(p => p.ProductName.DisplayName)
                .Take(10)
                .Select(p => new
                {
                    p.Id,
                    DisplayName = p.ProductName.DisplayName,
                    WeightType = p.Packaging != null && p.Packaging.TypeOfWeight != "nepostojeci"
                        ? p.Packaging.TypeOfWeight
                        : null,
                    Weight = p.Packaging != null ? (decimal?)p.Packaging.Weight : null,
                    NumberInPackaging = p.Packaging != null ? (int?)p.Packaging.NumberOfProductsInPackaging : null
                })
                .ToListAsync();

            return Ok(results);
        }

        // GET api/product/discounts?page=1
        [HttpGet("discounts")]
        [OutputCache(PolicyName = "discounts")]
        public async Task<IActionResult> GetDiscounts(int page = 1, int pageSize = 24)
        {
            var now = DateTime.Now;

            var products = await _db.Products
                .Include(p => p.ProductName)
                .Include(p => p.Packaging)
                .Include(p => p.ProductSellerPriceHistories)
                .Where(p => p.Status == true &&
                    p.ProductSellerPriceHistories.Any(h =>
                        (!h.StartPriceValidity.HasValue || h.StartPriceValidity <= now) &&
                        (!h.EndPriceValidity.HasValue || h.EndPriceValidity > now) &&
                        h.RegularPrice.HasValue &&
                        h.RegularPrice > h.Price))
                .OrderByDescending(p => p.ProductSellerPriceHistories
                    .OrderByDescending(h => h.TimeOfInsert)
                    .Select(h => h.TimeOfInsert)
                    .FirstOrDefault())
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var discountProductIds = products.Select(p => p.Id).ToList();
            var discountPhotoMap = (await _db.ProductPhotos
                .Where(ph => discountProductIds.Contains(ph.ProductId))
                .Select(ph => new { ph.ProductId, ph.Name, ph.Featured })
                .ToListAsync())
                .GroupBy(ph => ph.ProductId)
                .ToDictionary(g => g.Key,
                    g => g.FirstOrDefault(x => x.Featured == true) ?? g.FirstOrDefault());

            var result = products.Select(p =>
            {
                var prices = p.ProductSellerPriceHistories
                    .GroupBy(h => h.SellerId)
                    .Select(g =>
                    {
                        var latest = g.OrderByDescending(h => h.TimeOfInsert).First();
                        return new
                        {
                            SellerId = g.Key,
                            latest.Price,
                            latest.RegularPrice
                        };
                    })
                    .OrderBy(x => x.Price)
                    .Take(3)
                    .ToList();

                var lowestPrice = prices.FirstOrDefault();
                discountPhotoMap.TryGetValue(p.Id, out var photo);

                var discount = lowestPrice?.RegularPrice > 0 && lowestPrice?.RegularPrice > lowestPrice?.Price
                    ? Math.Round((1 - (lowestPrice.Price / lowestPrice.RegularPrice.Value)) * 100, 0)
                    : 0;

                return new
                {
                    p.Id,
                    Name = p.ProductName?.DisplayName,
                    NaMjeru = p.NaMjeru ?? false,
                    Photo = photo?.Name,
                    Price = lowestPrice?.Price,
                    RegularPrice = lowestPrice?.RegularPrice,
                    DiscountPercent = discount,
                    Weight = p.Packaging?.Weight,
                    WeightType = p.Packaging?.TypeOfWeight,
                    NumberInPackaging = p.Packaging?.NumberOfProductsInPackaging,
                    TypeOfPackaging = p.Packaging?.TypeOfPackaging,
                    Prices = prices
                };
            });

            return Ok(new { page, pageSize, data = result });
        }

        // Helper — rekurzivno uzima sve podkategorije
        private async Task<List<int>> GetCategoryIdsRecursive(int categoryId)
        {
            var allCategories = await _cache.GetOrCreateAsync("all_categories", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
                return await _db.ProductCategories.ToListAsync();
            });

            var result = new List<int>();

            void Collect(int id)
            {
                result.Add(id);
                var children = allCategories!.Where(c => c.ParentId == id);
                foreach (var child in children)
                    Collect(child.Id);
            }

            Collect(categoryId);
            return result;
        }

        // GET api/product/{id}/similar
        [HttpGet("{id}/similar")]
        public async Task<IActionResult> GetSimilarProducts(int id)
        {
            var similars = await _db.SimilarProducts
                .Where(sp => sp.ProductId == id)
                .OrderByDescending(sp => sp.SimilarityOcjena)
                .Take(10)
                .Include(sp => sp.SimilarProductNavigation)
                    .ThenInclude(p => p.ProductName)
                .Include(sp => sp.SimilarProductNavigation)
                    .ThenInclude(p => p.Packaging)
                .Include(sp => sp.SimilarProductNavigation)
                    .ThenInclude(p => p.ProductSellerPriceHistories)
                .ToListAsync();

            var similarIds = similars.Select(sp => sp.SimilarProductId).ToList();
            var photoMap = (await _db.ProductPhotos
                .Where(ph => similarIds.Contains(ph.ProductId))
                .Select(ph => new { ph.ProductId, ph.Name, ph.Featured })
                .ToListAsync())
                .GroupBy(ph => ph.ProductId)
                .ToDictionary(g => g.Key,
                    g => g.FirstOrDefault(x => x.Featured == true) ?? g.FirstOrDefault());

            var result = similars.Select(sp =>
            {
                var p = sp.SimilarProductNavigation;
                var prices = p.ProductSellerPriceHistories
                    .GroupBy(h => h.SellerId)
                    .Select(g =>
                    {
                        var latest = g.OrderByDescending(h => h.TimeOfInsert).First();
                        return new { SellerId = g.Key, latest.Price, latest.RegularPrice };
                    })
                    .OrderBy(x => x.Price)
                    .Take(3)
                    .ToList();

                var lowest = prices.FirstOrDefault();
                photoMap.TryGetValue(p.Id, out var photo);

                return new
                {
                    p.Id,
                    Name = p.ProductName?.DisplayName,
                    Photo = photo?.Name,
                    Price = lowest?.Price,
                    RegularPrice = lowest?.RegularPrice,
                    SimilarityScore = sp.SimilarityOcjena,
                    Prices = prices
                };
            });

            return Ok(result);
        }

        [HttpGet("{id}/photo")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPhoto(int id)
        {
            var photo = await _db.ProductPhotos
                .Where(p => p.ProductId == id)
                .Select(p => new { p.DataMobile })
                .FirstOrDefaultAsync();

            if (photo?.DataMobile == null)
                return NotFound();

            return File(photo.DataMobile, "image/webp");
        }

        [HttpGet("{id}/photo/web")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPhotoWeb(int id)
        {
            var photo = await _db.ProductPhotos
                .Where(p => p.ProductId == id)
                .Select(p => new { p.DataWeb })
                .FirstOrDefaultAsync();

            if (photo?.DataWeb == null)
                return NotFound();

            return File(photo.DataWeb, "image/webp");
        }
    }
}
