using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class SellersLocation
{
    public int Id { get; set; }

    public int SellerId { get; set; }

    public int LocationId { get; set; }

    public string? WorkingTime { get; set; }

    public virtual Location Location { get; set; } = null!;

    public virtual Seller Seller { get; set; } = null!;
}
