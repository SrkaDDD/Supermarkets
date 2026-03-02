using System;
using System.Collections.Generic;

namespace SUPERMARKETS.Infrastructure.Data.Models;

public partial class Seller
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<ProductDiscount> ProductDiscounts { get; set; } = new List<ProductDiscount>();

    public virtual ICollection<ProductSellerPriceHistory> ProductSellerPriceHistories { get; set; } = new List<ProductSellerPriceHistory>();

    public virtual ICollection<ProductSellerPriceHistoryForDiagram> ProductSellerPriceHistoryForDiagrams { get; set; } = new List<ProductSellerPriceHistoryForDiagram>();

    public virtual ICollection<SellersLocation> SellersLocations { get; set; } = new List<SellersLocation>();
}
