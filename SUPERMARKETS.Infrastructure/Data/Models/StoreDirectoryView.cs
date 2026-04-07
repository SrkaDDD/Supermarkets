using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class StoreDirectoryView
    {
        public int SellerLocationId { get; set; }
        public int SellerId { get; set; }
        public string? SellerName { get; set; }
        public int? LocationId { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public decimal? Longitude { get; set; }
        public decimal? Latitude { get; set; }
        public int? StoreId { get; set; }
        public string? PoslovnaJedinica { get; set; }
        public string? StoreName { get; set; }
    }
}
