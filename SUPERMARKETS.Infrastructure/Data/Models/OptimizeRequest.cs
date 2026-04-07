using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SUPERMARKETS.Infrastructure.Data.Models
{
    public class OptimizeRequest
    {
        public List<int> ProductIds { get; set; } = new();
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public double? RadiusKm { get; set; }
        public List<int>? SellerIds { get; set; }
    }
}
