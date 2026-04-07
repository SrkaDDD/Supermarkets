using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class SimilarProduct
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int SimilarProductId { get; set; }
    public decimal SimilarityOcjena { get; set; }

    public virtual Product Product { get; set; } = null!;
    public virtual Product SimilarProductNavigation { get; set; } = null!; // ← dodaj ovo
}
