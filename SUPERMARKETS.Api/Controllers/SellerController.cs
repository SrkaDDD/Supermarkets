using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SellerController : ControllerBase
    {
        private readonly SupermarketsContext _db;

        public SellerController(SupermarketsContext db)
        {
            _db = db;
        }

        // GET api/seller — sve prodavnice
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var sellers = await _db.Sellers
                .Select(s => new
                {
                    s.Id,
                    s.Name,
                    LocationCount = s.SellersLocations.Count
                })
                .OrderBy(s => s.Name)
                .ToListAsync();

            return Ok(sellers);
        }

        // GET api/seller/5 — jedna prodavnica sa lokacijama
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var seller = await _db.Sellers
                .Include(s => s.SellersLocations)
                    .ThenInclude(sl => sl.Location)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (seller == null)
                return NotFound();

            return Ok(new
            {
                seller.Id,
                seller.Name,
                Locations = seller.SellersLocations.Select(sl => new
                {
                    sl.Id,
                    sl.Location.Address,
                    sl.Location.City,
                    sl.Location.PostalCode,
                    sl.Location.Country,
                    sl.Location.Latitude,
                    sl.Location.Longitude,
                    sl.WorkingTime
                })
            });
        }

        // GET api/seller/nearby?lat=42.44&lng=19.26&radiusKm=5
        [HttpGet("nearby")]
        public async Task<IActionResult> GetNearby(
            double lat,
            double lng,
            double radiusKm = 5)
        {
            var locations = await _db.SellersLocations
                .Include(sl => sl.Seller)
                .Include(sl => sl.Location)
                .Where(sl =>
                    sl.Location.Latitude != null &&
                    sl.Location.Longitude != null)
                .ToListAsync();

            var nearby = locations
                .Select(sl => new
                {
                    SellerId = sl.Seller.Id,
                    SellerName = sl.Seller.Name,
                    LocationId = sl.Location.Id,
                    sl.Location.Address,
                    sl.Location.City,
                    sl.Location.Latitude,
                    sl.Location.Longitude,
                    sl.WorkingTime,
                    DistanceKm = Math.Round(
                        CalculateDistance(
                            lat, lng,
                            (double)sl.Location.Latitude!.Value,
                            (double)sl.Location.Longitude!.Value),
                        2)
                })
                .Where(x => x.DistanceKm <= radiusKm)
                .OrderBy(x => x.DistanceKm)
                .ToList();

            return Ok(nearby);
        }

        // Haversine formula za geo distancu
        private static double CalculateDistance(
            double lat1, double lon1,
            double lat2, double lon2)
        {
            const double R = 6371;
            var dLat = ToRad(lat2 - lat1);
            var dLon = ToRad(lon2 - lon1);
            var a =
                Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

        private static double ToRad(double deg) => deg * Math.PI / 180;
    }
}
/*```

`Ctrl + Shift + B` i ako prođe, testiraj:
```
curl "https://localhost:7183/api/seller" -k
```

I nearby sa koordinatama Podgorice:
```
curl "https://localhost:7183/api/seller/nearby?lat=42.44&lng=19.26&radiusKm=10" -k
*/