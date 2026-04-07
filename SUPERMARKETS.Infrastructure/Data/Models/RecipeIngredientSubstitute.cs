namespace SUPERMARKETS.Infrastructure.Data.Models
{
    /// <summary>
    /// Zamjene za namirnice — npr. parmezan → pljevaljski sir.
    /// AI koristi ovu tabelu za objasnjenje zamjene korisniku.
    /// </summary>
    public class RecipeIngredientSubstitute
    {
        public int Id { get; set; }
        public int IngredientId { get; set; }           // parmezan
        public int SubstituteIngredientId { get; set; } // pljevaljski sir
        public string? Note { get; set; }               // "Daje slican ukus pri topljenju"
        public int QualityRating { get; set; } = 3;     // 1-5, koliko dobra zamjena

        public RecipeIngredient Ingredient { get; set; } = null!;
        public RecipeIngredient SubstituteIngredient { get; set; } = null!;
    }
}
