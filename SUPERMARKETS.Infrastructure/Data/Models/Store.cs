using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class Store
    {
        public int Id { get; set; }
        public int SellerId { get; set; }
        public int? LocationId { get; set; }  // ← int? umjesto int
        public string? StoreName { get; set; }
        public string? StoreType { get; set; }
        public string? ExternalSource { get; set; }
        public string? ExternalStoreCode { get; set; }
        public string? WorkingTime { get; set; }
        public bool IsActive { get; set; } = true;
        public string? Notes { get; set; }
        public string? PoslovnaJedinica { get; set; }

        public virtual Seller Seller { get; set; } = null!;
        public virtual Location? Location { get; set; }  // ← nullable

    }
}
