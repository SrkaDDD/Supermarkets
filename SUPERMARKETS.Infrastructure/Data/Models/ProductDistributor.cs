using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ProductDistributor
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public int DistributorId { get; set; }

    public virtual Distributor Distributor { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;
}
