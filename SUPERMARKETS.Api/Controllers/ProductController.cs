using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductController : ControllerBase
    {
        private readonly SupermarketsContext _db;

        public ProductController(SupermarketsContext db)
        {
            _db = db;
        }

        // GET api/product?page=1&pageSize=24&categoryId=1&sort=0
        [HttpGet]
        public async Task<IActionResult> GetProducts(
            int page = 1,
            int pageSize = 24,
            int? categoryId = null,
            int sort = 0)
        {
            var now = DateTime.Now;

            var query = _db.Products
                .Include(p => p.ProductName)
                .Include(p => p.ProductPhotos)
                .Include(p => p.Packaging)
                .Include(p => p.Category)
                .Include(p => p.ProductSellerPriceHistories)
                .Where(p => p.Status == true)
                .AsQueryable();

            // Filter po kategoriji (uključuje podkategorije)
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

            var total = await query.CountAsync();

            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var result = products.Select(p =>
            {
                var latestPrice = p.ProductSellerPriceHistories
                    .OrderByDescending(h => h.TimeOfInsert)
                    .FirstOrDefault();

                var photo = p.ProductPhotos
                    .FirstOrDefault(ph => ph.Featured == true)
                    ?? p.ProductPhotos.FirstOrDefault();

                return new
                {
                    p.Id,
                    Name = p.ProductName?.DisplayName,
                    Category = p.Category?.Name,
                    p.CategoryId,
                    Photo = photo?.Name,
                    Price = latestPrice?.Price,
                    RegularPrice = latestPrice?.RegularPrice,
                    Weight = p.Packaging?.Weight,
                    WeightType = p.Packaging?.TypeOfWeight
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
        public async Task<IActionResult> Search(
            string q,
            int sort = 0,
            int page = 1,
            int pageSize = 24)
        {
            if (string.IsNullOrWhiteSpace(q))
                return BadRequest("Unesite pojam za pretragu.");

            var searchTerm = q.ToLower().Trim();

            var products = await _db.Products
                .Include(p => p.ProductName)
                .Include(p => p.ProductPhotos)
                .Include(p => p.Packaging)
                .Include(p => p.ProductSellerPriceHistories)
                .Where(p => p.Status == true && (
                    p.ProductName.DisplayName.ToLower().Contains(searchTerm) ||
                    p.ProductName.Name1.ToLower().Contains(searchTerm) ||
                    p.ProductName.Name2.ToLower().Contains(searchTerm) ||
                    p.ProductName.Name3.ToLower().Contains(searchTerm) ||
                    p.ProductName.Name4.ToLower().Contains(searchTerm) ||
                    p.ProductName.Name5.ToLower().Contains(searchTerm)
                ))
                .ToListAsync();

            var total = products.Count;

            var result = products
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p =>
                {
                    var latestPrice = p.ProductSellerPriceHistories
                        .OrderByDescending(h => h.TimeOfInsert)
                        .FirstOrDefault();

                    var photo = p.ProductPhotos
                        .FirstOrDefault(ph => ph.Featured == true)
                        ?? p.ProductPhotos.FirstOrDefault();

                    return new
                    {
                        p.Id,
                        Name = p.ProductName?.DisplayName,
                        Photo = photo?.Name,
                        Price = latestPrice?.Price,
                        RegularPrice = latestPrice?.RegularPrice,
                        Weight = p.Packaging?.Weight,
                        WeightType = p.Packaging?.TypeOfWeight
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

        // GET api/product/discounts?page=1
        [HttpGet("discounts")]
        public async Task<IActionResult> GetDiscounts(int page = 1, int pageSize = 24)
        {
            var now = DateTime.Now;

            var products = await _db.Products
                .Include(p => p.ProductName)
                .Include(p => p.ProductPhotos)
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

            var result = products.Select(p =>
            {
                var latestPrice = p.ProductSellerPriceHistories
                    .Where(h =>
                        (!h.StartPriceValidity.HasValue || h.StartPriceValidity <= now) &&
                        (!h.EndPriceValidity.HasValue || h.EndPriceValidity > now) &&
                        h.RegularPrice.HasValue && h.RegularPrice > h.Price)
                    .OrderByDescending(h => h.TimeOfInsert)
                    .FirstOrDefault();

                var photo = p.ProductPhotos
                    .FirstOrDefault(ph => ph.Featured == true)
                    ?? p.ProductPhotos.FirstOrDefault();

                var discount = latestPrice?.RegularPrice > 0
                    ? Math.Round((1 - (latestPrice.Price / latestPrice.RegularPrice.Value)) * 100, 0)
                    : 0;

                return new
                {
                    p.Id,
                    Name = p.ProductName?.DisplayName,
                    Photo = photo?.Name,
                    Price = latestPrice?.Price,
                    RegularPrice = latestPrice?.RegularPrice,
                    DiscountPercent = discount,
                    Weight = p.Packaging?.Weight,
                    WeightType = p.Packaging?.TypeOfWeight
                };
            });

            return Ok(new { page, pageSize, data = result });
        }

        // Helper — rekurzivno uzima sve podkategorije
        private async Task<List<int>> GetCategoryIdsRecursive(int categoryId)
        {
            var allCategories = await _db.ProductCategories.ToListAsync();
            var result = new List<int>();

            void Collect(int id)
            {
                result.Add(id);
                var children = allCategories.Where(c => c.ParentId == id);
                foreach (var child in children)
                    Collect(child.Id);
            }

            Collect(categoryId);
            return result;
        }
    }
}