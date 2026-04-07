using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class StoreGroup
    {
        public string SellerName { get; set; } = null!;
        public List<StoreItem> Items { get; set; } = new();
        public decimal Subtotal { get; set; }
        public double? Latitude { get; set; }   // NOVO
        public double? Longitude { get; set; }  // NOVO
        public string? Address { get; set; }    // NOVO
    }
}
