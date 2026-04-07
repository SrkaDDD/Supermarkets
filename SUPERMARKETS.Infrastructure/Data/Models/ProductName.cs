using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ProductName
{
    public int Id { get; set; }

    public string DisplayName { get; set; } = null!;

    public string? Name1 { get; set; }

    public string? Name2 { get; set; }

    public string? Name3 { get; set; }

    public string? Name4 { get; set; }

    public string? Name5 { get; set; }

    public string? Name6 { get; set; }

    public string? Name7 { get; set; }

    public string? Name8 { get; set; }

    public string? Name9 { get; set; }

    public string? Name10 { get; set; }

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();

    public virtual ICollection<ProductNameVariant> Variants { get; set; } = new List<ProductNameVariant>();
}
