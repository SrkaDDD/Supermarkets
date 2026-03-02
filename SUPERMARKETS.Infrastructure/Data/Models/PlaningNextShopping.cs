using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class PlaningNextShopping
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public int AccountId { get; set; }

    public DateTime? DateRange { get; set; }

    public virtual Account Account { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;
}
