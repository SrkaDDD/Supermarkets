using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class StorePriceItem
    {
        public int SellerId { get; set; }
        public string SellerName { get; set; } = null!;
        public int ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public decimal Price { get; set; }
    }
}
