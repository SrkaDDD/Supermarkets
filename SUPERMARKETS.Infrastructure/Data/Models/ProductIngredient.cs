using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ProductIngredient
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public int IngredientsId { get; set; }

    public decimal? Percentage { get; set; }

    public decimal? Weight { get; set; }

    public virtual Ingredient Ingredients { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;
}
