using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class CartItem
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public decimal Quantity { get; set; }

    public int? UserId { get; set; }

    public int? SellerId { get; set; }

    public string? SellerName { get; set; }

    public string? SessionId { get; set; }

    public virtual Product Product { get; set; } = null!;

    public virtual Account? User { get; set; }
}
