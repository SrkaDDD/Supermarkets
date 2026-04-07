using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data.Models;

namespace SUPERMARKETS.Infrastructure.Data
{
    public class CuisineSeedService
    {
        private readonly SupermarketsContext _db;

        private static readonly Dictionary<string, string> CuisineNames = new()
        {
            ["montenegrin"]  = "Crnogorska",
            ["balkan"]       = "Balkanska",
            ["italian"]      = "Italijanska",
            ["greek"]        = "Grčka",
            ["french"]       = "Francuska",
            ["japanese"]     = "Japanska",
            ["chinese"]      = "Kineska",
            ["indian"]       = "Indijska",
            ["thai"]         = "Tajlandska",
            ["mexican"]      = "Meksička",
            ["argentinian"]  = "Argentinska",
            ["international"] = "Internacionalna",
            ["spain"]        = "Španska",
            ["turkish"]      = "Turska",
            ["american"]     = "Američka",
            ["arabian"]      = "Arapska",
            ["german"]       = "Njemačka",
        };

        public CuisineSeedService(SupermarketsContext db)
        {
            _db = db;
        }

        public async Task SeedAsync(string jsonFolderPath)
        {
            // Load existing ingredients into memory for deduplication
            var ingredientCache = await _db.RecipeIngredients
                .ToDictionaryAsync(i => i.Name.ToLower(), i => i);

            foreach (var (cuisineKey, cuisineName) in CuisineNames)
            {
                // Find the JSON file
                var filePath = Directory.GetFiles(jsonFolderPath, $"{cuisineKey}_cuisine_json*")
                    .FirstOrDefault();

                if (filePath == null)
                {
                    Console.WriteLine($"[SEED] Fajl nije pronađen za: {cuisineKey}");
                    continue;
                }

                // Skip if cuisine already seeded
                var existingCuisine = await _db.Cuisines
                    .FirstOrDefaultAsync(c => c.CuisineKey == cuisineKey);

                if (existingCuisine != null && await _db.Meals.AnyAsync(m => m.CuisineId == existingCuisine.Id))
                {
                    Console.WriteLine($"[SEED] Već postoji: {cuisineName} ({await _db.Meals.CountAsync(m => m.CuisineId == existingCuisine.Id)} jela)");
                    continue;
                }

                Console.WriteLine($"[SEED] Učitavam: {cuisineName}...");

                var json = await File.ReadAllTextAsync(filePath);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                var mealsArray = root.TryGetProperty("meals", out var m) ? m : root;

                // Upsert cuisine
                var cuisine = existingCuisine ?? new Cuisine
                {
                    CuisineKey = cuisineKey,
                    Name = cuisineName
                };
                if (existingCuisine == null)
                {
                    _db.Cuisines.Add(cuisine);
                    await _db.SaveChangesAsync();
                }

                int mealCount = 0;
                foreach (var mealEl in mealsArray.EnumerateArray())
                {
                    var meal = new Meal
                    {
                        CuisineId       = cuisine.Id,
                        Name            = mealEl.GetProperty("name").GetString()!,
                        MealType        = mealEl.GetProperty("mealType").GetString()!,
                        IsFasting       = mealEl.GetProperty("isFasting").GetBoolean(),
                        PrepTimeMinutes = mealEl.GetProperty("prepTimeMinutes").GetInt32(),
                        Description     = mealEl.TryGetProperty("description", out var desc) ? desc.GetString() : null,
                        Instructions    = mealEl.TryGetProperty("instructions", out var instr)
                                            ? instr.GetRawText()
                                            : null,
                    };

                    _db.Meals.Add(meal);
                    await _db.SaveChangesAsync(); // get meal.Id

                    // Ingredients
                    if (mealEl.TryGetProperty("ingredients", out var ingredients))
                    {
                        foreach (var ingEl in ingredients.EnumerateArray())
                        {
                            var ingName = ingEl.GetProperty("name").GetString()!.Trim().ToLower();
                            var unit    = ingEl.GetProperty("unit").GetString()!.Trim().ToLower();
                            var amount  = ingEl.GetProperty("amount").GetDecimal();
                            var isOpt   = ingEl.GetProperty("isOptional").GetBoolean();

                            // Deduplicate ingredients - check cache first, then DB
                            if (!ingredientCache.TryGetValue(ingName, out var ingredient))
                            {
                                ingredient = await _db.RecipeIngredients
                                    .FirstOrDefaultAsync(r => r.Name == ingName);

                                if (ingredient == null)
                                {
                                    ingredient = new RecipeIngredient { Name = ingName, Unit = unit };
                                    _db.RecipeIngredients.Add(ingredient);
                                    await _db.SaveChangesAsync();
                                }
                                ingredientCache[ingName] = ingredient;
                            }

                            _db.MealIngredients.Add(new MealIngredient
                            {
                                MealId              = meal.Id,
                                RecipeIngredientId  = ingredient.Id,
                                Amount              = amount,
                                IsOptional          = isOpt,
                            });
                        }
                        await _db.SaveChangesAsync();
                    }

                    mealCount++;
                }

                Console.WriteLine($"[SEED] ✓ {cuisineName}: {mealCount} jela uneseno.");
            }

            Console.WriteLine("[SEED] Završeno.");
        }
    }
}
