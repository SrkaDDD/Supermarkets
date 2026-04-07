namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class Meal
    {
        public int Id { get; set; }
        public int CuisineId { get; set; }
        public string Name { get; set; } = null!;
        public string MealType { get; set; } = null!;   // breakfast/lunch/dinner/soup/salad/starter/snack/bread/dessert
        public bool IsFasting { get; set; }
        public int PrepTimeMinutes { get; set; }
        public string? Description { get; set; }
        public string? Instructions { get; set; }       // JSON array of steps, stored as string
        public string? ImagePath { get; set; }          // wwwroot/meals/montenegrin_1.jpg

        public Cuisine Cuisine { get; set; } = null!;
        public ICollection<MealIngredient> MealIngredients { get; set; } = new List<MealIngredient>();
    }
}
