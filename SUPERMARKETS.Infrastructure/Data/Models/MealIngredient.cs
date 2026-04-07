namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class MealIngredient
    {
        public int Id { get; set; }
        public int MealId { get; set; }
        public int RecipeIngredientId { get; set; }
        public decimal Amount { get; set; }         // kolicina za 1 osobu
        public bool IsOptional { get; set; }

        public Meal Meal { get; set; } = null!;
        public RecipeIngredient RecipeIngredient { get; set; } = null!;
    }
}
