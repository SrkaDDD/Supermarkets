using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoryController : ControllerBase
    {
        private readonly SupermarketsContext _db;

        public CategoryController(SupermarketsContext db)
        {
            _db = db;
        }

        // GET api/category — sve kategorije u hijerarhiji
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var all = await _db.ProductCategories.ToListAsync();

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
            var all = await _db.ProductCategories.ToListAsync();

            var category = all.FirstOrDefault(c => c.Id == id);
            if (category == null)
                return NotFound();

            return Ok(MapCategory(category, all));
        }

        // GET api/category/flat
        [HttpGet("flat")]
        public async Task<IActionResult> GetFlat()
        {
            var categories = await _db.ProductCategories
                .OrderBy(c => c.Name)
                .Select(c => new
                {
                    c.Id,
                    c.Name,
                    c.ParentId
                })
                .ToListAsync();

            return Ok(categories);
        }

        // Rekurzivni mapper za hijerarhiju
        private object MapCategory(
            Infrastructure.Data.Models.ProductCategory category,
            List<Infrastructure.Data.Models.ProductCategory> all)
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
/*```

`Ctrl + Shift + B` i ako prođe, pokreni i testiraj:
```
curl "https://localhost:7183/api/category/flat" -k
*/