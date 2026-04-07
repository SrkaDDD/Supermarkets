using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class FamilyGroup
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string OwnerId { get; set; } = null!;       // AspNetUsers.Id
        public string InviteCode { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }

        // Navigation
        public ICollection<FamilyMember> Members { get; set; } = new List<FamilyMember>();
        public ICollection<SharedCartItem> CartItems { get; set; } = new List<SharedCartItem>();
    }
}
