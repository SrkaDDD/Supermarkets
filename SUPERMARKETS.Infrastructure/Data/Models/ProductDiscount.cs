using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ProductDiscount
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public int SellerId { get; set; }

    public string DiscountName { get; set; } = null!;

    public decimal DiscountPercent { get; set; }

    public decimal OldPrice { get; set; }

    public decimal NewPrice { get; set; }

    public DateTime DateStart { get; set; }

    public DateTime? TimeOfInsert { get; set; }

    public DateTime DateEnd { get; set; }

    public virtual Product Product { get; set; } = null!;

    public virtual Seller Seller { get; set; } = null!;
}
