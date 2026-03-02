using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class PriceChase
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public int AccountId { get; set; }

    public decimal Price { get; set; }

    public decimal ExpectedPrice { get; set; }

    public virtual Account Account { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;
}
