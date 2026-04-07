using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class FamilyMember
    {
        public int Id { get; set; }
        public int FamilyGroupId { get; set; }
        public string UserId { get; set; } = null!;        // AspNetUsers.Id
        public string? Nickname { get; set; }
        public string Role { get; set; } = "member";       // 'owner' | 'member'
        public DateTime JoinedAt { get; set; }

        // Navigation
        public FamilyGroup? FamilyGroup { get; set; }
    }
}
