namespace SUPERMARKETS.Infrastructure.Data.Models
{
    /// <summary>
    /// Normalizovani katalog namirnica za recepte.
    /// Odvojen od postojece tabele Ingredients koja se koristi za proizvode.
    /// </summary>
    public class RecipeIngredient
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;   // "kukuruzno brasno", "paradajz"...
        public string Unit { get; set; } = null!;   // "g", "ml", "kom", "kg"

        public int? GroupId { get; set; }
        public virtual IngredientGroup? Group { get; set; }

        public ICollection<MealIngredient> MealIngredients { get; set; } = new List<MealIngredient>();
        public ICollection<RecipeIngredientSubstitute> Substitutes { get; set; } = new List<RecipeIngredientSubstitute>();
    }
}
