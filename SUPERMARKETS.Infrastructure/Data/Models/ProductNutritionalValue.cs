using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ProductNutritionalValue
{
    public int Id { get; set; }

    public int? ProductId { get; set; }

    public decimal? Energy { get; set; }

    public decimal? Fat { get; set; }

    public decimal? SaturatedFattyAcids { get; set; }

    public decimal? UnSaturatedFattyAcids { get; set; }

    public decimal? Proteins { get; set; }

    public decimal? CarboHidrates { get; set; }

    public decimal? FromWichSugars { get; set; }

    public decimal? Fibers { get; set; }

    public decimal? Salt { get; set; }

    public virtual Product? Product { get; set; }
}
