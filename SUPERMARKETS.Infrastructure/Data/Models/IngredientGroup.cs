namespace SUPERMARKETS.Infrastructure.Data.Models
{
    /// <summary>
    /// Hijerarhijska taksonomija namirnica za matchovanje frižidera i recepata.
    /// Level 0 = korijen (sir, pasta, meso...)
    /// Level 1 = podkategorija (sir_tvrdi, pasta_kratka...)
    /// Level 2 = leaf / specifični tip (parmezan, penne...)
    /// </summary>
    public class IngredientGroup
    {
        public int     Id       { get; set; }
        public int?    ParentId { get; set; }
        public string  Name     { get; set; } = null!;   // interni ključ, npr "sir_tvrdi"
        public string  Label    { get; set; } = null!;   // čitljivo ime, npr "Tvrdi sir"
        public int     Level    { get; set; }            // 0=root, 1=sub, 2=leaf

        public virtual IngredientGroup?            Parent   { get; set; }
        public virtual ICollection<IngredientGroup> Children { get; set; } = new List<IngredientGroup>();
        public virtual ICollection<RecipeIngredient> RecipeIngredients { get; set; } = new List<RecipeIngredient>();
    }
}
