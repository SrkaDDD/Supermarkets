using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class ProductSellerPriceHistory
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public int SellerId { get; set; }

    public DateTime TimeOfInsert { get; set; }

    public decimal Price { get; set; }

    public decimal? RegularPrice { get; set; }

    public decimal? SellerReportDropPercentage { get; set; }

    public DateTime? StartPriceValidity { get; set; }

    public DateTime? EndPriceValidity { get; set; }

    public string? LoginUsername { get; set; }

    public DateTime? InsertDateTime { get; set; }

    public string? PromotionType { get; set; }

    public string? Source { get; set; }

    public bool? IsActive { get; set; }

    public int? StoreId { get; set; }

    public virtual Product Product { get; set; } = null!;

    public virtual Seller Seller { get; set; } = null!;
}
