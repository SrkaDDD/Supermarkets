using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Admin.Models;

public partial class ProductNameVariant
{
    public int Id { get; set; }

    public int ProductNameId { get; set; }

    public string Variant { get; set; } = null!;

    public string? NormalizedVariant { get; set; }

    public virtual ProductName ProductName { get; set; } = null!;
}
