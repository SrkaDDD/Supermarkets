using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Admin.Models;

public partial class ProductDescription
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public string? ShortDecription { get; set; }

    public string? LongDescription { get; set; }

    public string? Sastav { get; set; }

    public virtual Product Product { get; set; } = null!;
}
