using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class SharedCartItem
    {
        public int Id { get; set; }
        public int FamilyGroupId { get; set; }
        public string AddedByUserId { get; set; } = null!; // AspNetUsers.Id
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
        public DateTime AddedAt { get; set; }
        public string? Note { get; set; }

        // Navigation
        public FamilyGroup? FamilyGroup { get; set; }
        public Product? Product { get; set; }
    }
}
