using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class StoreGroupResult
    {
        public int SellerId { get; set; }
        public string SellerName { get; set; } = null!;
        public List<StoreItemResult> Items { get; set; } = new();
        public decimal Subtotal { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? Address { get; set; }
    }
}
