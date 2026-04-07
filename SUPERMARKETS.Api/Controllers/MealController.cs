using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/meal")]
    public class MealController : ControllerBase
    {
        private readonly SupermarketsContext _db;
        private readonly CuisineSeedService _seedService;
        private readonly IWebHostEnvironment _env;

        public MealController(SupermarketsContext db, CuisineSeedService seedService, IWebHostEnvironment env)
        {
            _db = db;
            _seedService = seedService;
            _env = env;
        }

        // GET api/meal/cuisines
        [HttpGet("cuisines")]
        public async Task<IActionResult> GetCuisines()
        {
            var cuisines = await _db.Cuisines
                .OrderBy(c => c.Id)
                .Select(c => new { c.Id, c.Name, c.CuisineKey })
                .ToListAsync();
            return Ok(cuisines);
        }

        // GET api/meal/list?cuisineKey=italian&mealType=lunch&isFasting=false
        [HttpGet("list")]
        public async Task<IActionResult> GetMeals(
            [FromQuery] string? cuisineKey,
            [FromQuery] string? mealType,
            [FromQuery] bool? isFasting)
        {
            var query = _db.Meals.Include(m => m.Cuisine).AsQueryable();

            if (!string.IsNullOrEmpty(cuisineKey))
                query = query.Where(m => m.Cuisine.CuisineKey == cuisineKey);

            if (!string.IsNullOrEmpty(mealType))
                query = query.Where(m => m.MealType == mealType);

            if (isFasting.HasValue)
                query = query.Where(m => m.IsFasting == isFasting.Value);

            var meals = await query
                .OrderBy(m => m.Id)
                .Select(m => new
                {
                    m.Id,
                    m.Name,
                    m.MealType,
                    m.IsFasting,
                    m.PrepTimeMinutes,
                    m.Description,
                    m.ImagePath,
                    CuisineKey = m.Cuisine.CuisineKey,
                    CuisineName = m.Cuisine.Name
                })
                .ToListAsync();

            return Ok(meals);
        }

        // GET api/meal/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetMeal(int id)
        {
            var meal = await _db.Meals
                .Include(m => m.Cuisine)
                .Include(m => m.MealIngredients)
                    .ThenInclude(mi => mi.RecipeIngredient)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (meal == null) return NotFound();

            return Ok(new
            {
                meal.Id,
                meal.Name,
                meal.MealType,
                meal.IsFasting,
                meal.PrepTimeMinutes,
                meal.Description,
                meal.Instructions,
                meal.ImagePath,
                CuisineKey = meal.Cuisine.CuisineKey,
                CuisineName = meal.Cuisine.Name,
                Ingredients = meal.MealIngredients.Select(mi => new
                {
                    Name       = mi.RecipeIngredient.Name,
                    Amount     = mi.Amount,
                    Unit       = mi.RecipeIngredient.Unit,
                    IsOptional = mi.IsOptional
                })
            });
        }

        // POST api/meal/seed  (admin only - runs the seed)
        [HttpPost("seed")]
        public async Task<IActionResult> Seed([FromQuery] string? adminKey)
        {
            if (adminKey != "supermarkets2026")
                return Unauthorized();

            var jsonFolder = Path.Combine(_env.ContentRootPath, "..", "..") ;
            // Try to find the folder with cuisine files
            var searchPaths = new[]
            {
                Path.Combine(_env.ContentRootPath, ".."),
                Path.Combine(_env.ContentRootPath, "..", ".."),
                @"C:\Projects\Supermarkets"
            };

            string? foundFolder = null;
            foreach (var path in searchPaths)
            {
                var full = Path.GetFullPath(path);
                if (Directory.GetFiles(full, "montenegrin_cuisine_json*").Any())
                {
                    foundFolder = full;
                    break;
                }
            }

            if (foundFolder == null)
                return BadRequest("JSON folder nije pronađen.");

            await _seedService.SeedAsync(foundFolder);
            var mealCount = await _db.Meals.CountAsync();
            var cuisineCount = await _db.Cuisines.CountAsync();
            return Ok(new { message = "Seed završen.", cuisines = cuisineCount, meals = mealCount });
        }
    }
}
