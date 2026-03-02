using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class Packaging
{
    public int Id { get; set; }

    public string? TypeOfPackaging { get; set; }

    public string TypeOfWeight { get; set; } = null!;

    public decimal Weight { get; set; }

    public decimal TotalWeight { get; set; }

    public int NumberOfProductsInPackaging { get; set; }

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}
