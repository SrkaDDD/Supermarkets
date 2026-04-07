using System;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class UserCartItem
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
        public int ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public decimal Quantity { get; set; }
        public bool NaMjeru { get; set; }
        public DateTime UpdatedAt { get; set; }

        public Product? Product { get; set; }
    }
}
