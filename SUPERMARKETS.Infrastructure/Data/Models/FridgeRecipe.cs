using System;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public partial class FridgeRecipe
    {
        public int Id { get; set; }
        public int? AccountId { get; set; }
        public string? GoogleUserId { get; set; }
        public DateTime GeneratedAt { get; set; }
        public string? Filter { get; set; }
        public string RecipeJson { get; set; } = null!;

        public virtual Account Account { get; set; } = null!;
    }
}