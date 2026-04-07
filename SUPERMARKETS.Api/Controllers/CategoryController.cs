using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoryController : ControllerBase
    {
        private readonly SupermarketsContext _db;
        private readonly IMemoryCache _cache;

        public CategoryController(SupermarketsContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        private async Task<List<ProductCategory>> GetAllCategoriesCachedAsync()
        {
            return await _cache.GetOrCreateAsync("all_categories", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
                return await _db.ProductCategories.ToListAsync();
            }) ?? new List<ProductCategory>();
        }

        // GET api/category
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var all = await GetAllCategoriesCachedAsync();

            var roots = all
                .Where(c => c.ParentId == null)
                .Select(c => MapCategory(c, all))
                .ToList();

            return Ok(roots);
        }

        // GET api/category/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var all = await GetAllCategoriesCachedAsync();

            var category = all.FirstOrDefault(c => c.Id == id);
            if (category == null)
                return NotFound();

            return Ok(MapCategory(category, all));
        }

        // GET api/category/flat
        [HttpGet("flat")]
        public async Task<IActionResult> GetFlat()
        {
            var all = await GetAllCategoriesCachedAsync();

            var result = all
                .OrderBy(c => c.Name)
                .Select(c => new { c.Id, c.Name, c.ParentId })
                .ToList();

            return Ok(result);
        }

        private object MapCategory(ProductCategory category, List<ProductCategory> all)
        {
            var children = all
                .Where(c => c.ParentId == category.Id)
                .Select(c => MapCategory(c, all))
                .ToList();

            return new
            {
                category.Id,
                category.Name,
                category.ParentId,
                Children = children
            };
        }
    }
}
