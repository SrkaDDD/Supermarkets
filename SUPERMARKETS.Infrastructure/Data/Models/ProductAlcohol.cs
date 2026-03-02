using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ProductAlcohol
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public decimal AlcoholPercent { get; set; }

    public virtual Product Product { get; set; } = null!;
}
