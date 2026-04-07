using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class ScannedReceipt
    {
        public int Id { get; set; }
        public string Iic { get; set; } = null!;
        public string? UserId { get; set; }
        public string? GoogleUserId { get; set; }
        public string? SellerName { get; set; }
        public int? ItemCount { get; set; }
        public decimal? TotalAmount { get; set; }
        public DateTime ScannedAt { get; set; } = DateTime.Now;
    }
}
