using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Admin.Models;

public partial class ProductName
{
    public int Id { get; set; }

    public string DisplayName { get; set; } = null!;

    public string? NormalizedDisplayName { get; set; }

    public virtual ICollection<ProductNameVariant> ProductNameVariants { get; set; } = new List<ProductNameVariant>();

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}
