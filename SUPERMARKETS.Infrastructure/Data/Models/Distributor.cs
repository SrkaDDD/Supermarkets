using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class Distributor
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Country { get; set; }

    public string? Address { get; set; }

    public virtual ICollection<ProductDistributor> ProductDistributors { get; set; } = new List<ProductDistributor>();
}
