using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;
using System.Security.Claims;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/family/cart")]
    [Authorize]
    public class SharedCartController : ControllerBase
    {
        private readonly SupermarketsContext _db;

        public SharedCartController(SupermarketsContext db)
        {
            _db = db;
        }

        // ── helpers ─────────────────────────────────────────────────────────

        private string CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? throw new UnauthorizedAccessException("Nema korisničkog ID-a u tokenu.");

        // Vrati groupId korisnika ili vrati null ako nije u grupi
        private async Task<int?> GetGroupIdAsync(string userId)
        {
            var member = await _db.FamilyMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.UserId == userId);
            return member?.FamilyGroupId;
        }

        // ── GET /api/family/cart ─────────────────────────────────────────────
        // Vrati sve stavke zajedničke korpe sa podacima o produktu i ko je dodao
        [HttpGet]
        public async Task<IActionResult> GetCart()
        {
            var userId = CurrentUserId;
            var groupId = await GetGroupIdAsync(userId);
            if (groupId == null)
                return NotFound("Nisi član nijedne familijske grupe.");

            var items = await _db.SharedCartItems
                .AsNoTracking()
                .Where(i => i.FamilyGroupId == groupId)
                .Include(i => i.Product)
                    .ThenInclude(p => p!.ProductName)
                .Include(i => i.Product)
                    .ThenInclude(p => p!.ProductSellerPriceHistories)
                .OrderBy(i => i.AddedAt)
                .ToListAsync();

            var cartProductIds = items.Select(i => i.ProductId).Distinct().ToList();

            var cartPhotoMap = (await _db.ProductPhotos
                .Where(ph => cartProductIds.Contains(ph.ProductId))
                .Select(ph => new { ph.ProductId, ph.Name, ph.Featured })
                .ToListAsync())
                .GroupBy(ph => ph.ProductId)
                .ToDictionary(g => g.Key,
                    g => g.FirstOrDefault(x => x.Featured == true) ?? g.FirstOrDefault());

            var userIds = items.Select(i => i.AddedByUserId).Distinct().ToList();

            // Lookup display names iz oba tipa korisnika (regularni + Google)
            var nameMap = await BuildNameMapAsync(userIds);

            // Override sa family nicknameom ako postoji
            var nicknames = await _db.FamilyMembers
                .AsNoTracking()
                .Where(m => m.FamilyGroupId == groupId && userIds.Contains(m.UserId) && m.Nickname != null)
                .Select(m => new { m.UserId, m.Nickname })
                .ToListAsync();
            foreach (var n in nicknames)
                nameMap[n.UserId] = n.Nickname!;

            var result = items.Select(i =>
            {
                cartPhotoMap.TryGetValue(i.ProductId, out var photo);

                var lowestPrice = i.Product?.ProductSellerPriceHistories
                    .GroupBy(h => h.SellerId)
                    .Select(g => g.OrderByDescending(h => h.TimeOfInsert).First())
                    .OrderBy(h => h.Price)
                    .FirstOrDefault();

                return new
                {
                    i.Id,
                    i.ProductId,
                    ProductName = i.Product?.ProductName?.DisplayName ?? "",
                    Photo = photo?.Name,
                    Price = lowestPrice?.Price,
                    i.Quantity,
                    i.Note,
                    i.AddedAt,
                    AddedByUserId = i.AddedByUserId,
                    AddedByName = nameMap.GetValueOrDefault(i.AddedByUserId, "Korisnik"),
                    IsMyItem = i.AddedByUserId == userId,
                    NaMjeru = i.Product?.NaMjeru ?? false
                };
            });

            // Ukupan zbir grupe
            var total = result.Sum(i => (i.Price ?? 0m) * i.Quantity);

            return Ok(new
            {
                GroupId = groupId,
                Total = Math.Round(total, 2),
                Items = result
            });
        }

        // ── POST /api/family/cart/add ────────────────────────────────────────
        // Dodaj proizvod u zajedničku korpu.
        // Ako isti korisnik već ima taj proizvod — poveća quantity, ne kreira duplikat.
        [HttpPost("add")]
        public async Task<IActionResult> Add([FromBody] AddToSharedCartDto dto)
        {
            var userId = CurrentUserId;
            var groupId = await GetGroupIdAsync(userId);
            if (groupId == null)
                return NotFound("Nisi član nijedne familijske grupe.");

            // Provjeri da li product postoji
            var productExists = await _db.Products.AnyAsync(p => p.Id == dto.ProductId);
            if (!productExists)
                return BadRequest($"Proizvod ID={dto.ProductId} ne postoji.");

            // Duplikat: isti korisnik je već dodao isti proizvod
            var existing = await _db.SharedCartItems
                .FirstOrDefaultAsync(i =>
                    i.FamilyGroupId == groupId &&
                    i.ProductId == dto.ProductId &&
                    i.AddedByUserId == userId);

            if (existing != null)
            {
                existing.Quantity += dto.Quantity > 0 ? dto.Quantity : 1;
                if (dto.Note != null) existing.Note = dto.Note.Trim();
                await _db.SaveChangesAsync();
                return Ok(new { existing.Id, existing.Quantity, Updated = true });
            }

            var item = new SharedCartItem
            {
                FamilyGroupId = groupId.Value,
                AddedByUserId = userId,
                ProductId = dto.ProductId,
                Quantity = dto.Quantity > 0 ? dto.Quantity : 1,
                Note = dto.Note?.Trim()
            };
            _db.SharedCartItems.Add(item);
            await _db.SaveChangesAsync();

            return Ok(new { item.Id, item.Quantity, Updated = false });
        }

        // ── PUT /api/family/cart/{itemId}/qty ────────────────────────────────
        // Promijeni količinu — samo vlasnik stavke ili owner grupe
        [HttpPut("{itemId:int}/qty")]
        public async Task<IActionResult> UpdateQuantity(int itemId, [FromBody] UpdateQtyDto dto)
        {
            var userId = CurrentUserId;
            var groupId = await GetGroupIdAsync(userId);
            if (groupId == null) return NotFound("Nisi član nijedne grupe.");

            var item = await _db.SharedCartItems
                .FirstOrDefaultAsync(i => i.Id == itemId && i.FamilyGroupId == groupId);
            if (item == null) return NotFound("Stavka nije pronađena.");

            // Svaki član grupe može mijenjati količinu bilo koje stavke

            if (dto.Quantity <= 0)
            {
                _db.SharedCartItems.Remove(item);
            }
            else
            {
                item.Quantity = dto.Quantity;
            }

            await _db.SaveChangesAsync();
            return Ok();
        }

        // ── DELETE /api/family/cart/{itemId} ─────────────────────────────────
        // Ukloni stavku — samo vlasnik stavke ili owner grupe
        [HttpDelete("{itemId:int}")]
        public async Task<IActionResult> RemoveItem(int itemId)
        {
            var userId = CurrentUserId;
            var groupId = await GetGroupIdAsync(userId);
            if (groupId == null) return NotFound("Nisi član nijedne grupe.");

            var item = await _db.SharedCartItems
                .FirstOrDefaultAsync(i => i.Id == itemId && i.FamilyGroupId == groupId);
            if (item == null) return NotFound("Stavka nije pronađena.");

            // Svaki član grupe može ukloniti bilo koju stavku
            _db.SharedCartItems.Remove(item);
            await _db.SaveChangesAsync();
            return Ok();
        }

        // ── DELETE /api/family/cart/clear ────────────────────────────────────
        // Obriši SVE stavke iz zajedničke korpe — samo owner grupe
        [HttpDelete("clear")]
        public async Task<IActionResult> Clear()
        {
            var userId = CurrentUserId;
            var group = await _db.FamilyGroups
                .FirstOrDefaultAsync(g => g.OwnerId == userId && g.IsActive);
            if (group == null)
                return Forbid();

            var items = await _db.SharedCartItems
                .Where(i => i.FamilyGroupId == group.Id)
                .ToListAsync();

            _db.SharedCartItems.RemoveRange(items);
            await _db.SaveChangesAsync();
            return Ok(new { Removed = items.Count });
        }

        // ── DELETE /api/family/cart/clear-mine ──────────────────────────────
        // Korisnik briše samo SVOJE stavke iz zajedničke korpe
        [HttpDelete("clear-mine")]
        public async Task<IActionResult> ClearMine()
        {
            var userId = CurrentUserId;
            var groupId = await GetGroupIdAsync(userId);
            if (groupId == null) return NotFound("Nisi član nijedne grupe.");

            var items = await _db.SharedCartItems
                .Where(i => i.FamilyGroupId == groupId && i.AddedByUserId == userId)
                .ToListAsync();

            _db.SharedCartItems.RemoveRange(items);
            await _db.SaveChangesAsync();
            return Ok(new { Removed = items.Count });
        }

        // ── POST /api/family/cart/sync ───────────────────────────────────────
        // MAUI šalje cijelu svoju lokalnu korpu odjednom (bulk upsert).
        // Korisno pri prvom pokretanju ili nakon offline perioda.
        // Stavke koje korisnik već ima u shared korpi se ZAMIJENE novom listom.
        [HttpPost("sync")]
        public async Task<IActionResult> Sync([FromBody] SyncCartDto dto)
        {
            var userId = CurrentUserId;
            var groupId = await GetGroupIdAsync(userId);
            if (groupId == null)
                return NotFound("Nisi član nijedne familijske grupe.");

            // Validacija: svi productId-evi moraju postojati
            var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToList();
            var existingProductIds = await _db.Products
                .Where(p => productIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync();

            var missingIds = productIds.Except(existingProductIds).ToList();
            if (missingIds.Any())
                return BadRequest(new { error = "Neki ProductId-evi ne postoje.", missing = missingIds });

            // Obrisi stare stavke od ovog korisnika u grupi
            var oldItems = await _db.SharedCartItems
                .Where(i => i.FamilyGroupId == groupId && i.AddedByUserId == userId)
                .ToListAsync();
            _db.SharedCartItems.RemoveRange(oldItems);

            // Dodaj nove
            var newItems = dto.Items
                .Where(i => i.Quantity > 0)
                .Select(i => new SharedCartItem
                {
                    FamilyGroupId = groupId.Value,
                    AddedByUserId = userId,
                    ProductId = i.ProductId,
                    Quantity = i.Quantity,
                    Note = i.Note?.Trim()
                })
                .ToList();

            _db.SharedCartItems.AddRange(newItems);
            await _db.SaveChangesAsync();

            return Ok(new { Synced = newItems.Count });
        }

        // ── POST /api/family/cart/optimize ───────────────────────────────────
        // Optimizuj cijelu zajedničku korpu.
        // Vraća isti format kao ShoppingController/optimize, plus AssignedTo per stavku.
        // AssignTo u requestu je opcionalan — ako se pošalje, svaka prodavnica dobija
        // jednog člana koji tamo ide.
        [HttpPost("optimize")]
        public async Task<IActionResult> Optimize([FromBody] FamilyOptimizeRequest request)
        {
            var userId = CurrentUserId;
            var groupId = await GetGroupIdAsync(userId);
            if (groupId == null)
                return NotFound("Nisi član nijedne familijske grupe.");

            // Pokupi sve stavke iz shared korpe ove grupe
            var cartItems = await _db.SharedCartItems
                .AsNoTracking()
                .Where(i => i.FamilyGroupId == groupId)
                .ToListAsync();

            if (!cartItems.Any())
                return BadRequest("Zajednička korpa je prazna.");

            // Aggraguj količine po ProductId (više članova može dodati isti proizvod)
            var productIds = cartItems
                .GroupBy(i => i.ProductId)
                .Select(g => g.Key)
                .ToList();

            // Pokupi cijene — isti kod kao u ShoppingController.Optimize
            var allLocations = await _db.StoreDirectory.ToListAsync();

            List<int>? allowedSellerIds = null;
            if (request.Latitude.HasValue && request.Longitude.HasValue && request.RadiusKm.HasValue)
            {
                var nearby = allLocations
                    .Where(l => l.Latitude.HasValue && l.Longitude.HasValue)
                    .Where(l => HaversineKm(
                        request.Latitude.Value, request.Longitude.Value,
                        (double)l.Latitude!.Value, (double)l.Longitude!.Value) <= request.RadiusKm.Value)
                    .ToList();

                if (!nearby.Any())
                    return Ok(new { noStoresInRadius = true, radiusKm = request.RadiusKm });

                allowedSellerIds = nearby.Select(l => l.SellerId).Distinct().ToList();
            }

            if (request.SellerIds != null && request.SellerIds.Any())
            {
                allowedSellerIds = allowedSellerIds == null
                    ? request.SellerIds
                    : allowedSellerIds.Intersect(request.SellerIds).ToList();
            }

            var pricesQuery = _db.ProductSellerPriceHistories
                .Include(h => h.Product).ThenInclude(p => p.ProductName)
                .Include(h => h.Seller)
                .Where(h => productIds.Contains(h.ProductId));

            if (allowedSellerIds != null)
                pricesQuery = pricesQuery.Where(h => allowedSellerIds.Contains(h.SellerId));

            var prices = await pricesQuery.ToListAsync();

            var latestPricesPerSeller = prices
                .GroupBy(h => new { h.ProductId, h.SellerId })
                .Select(g => g.OrderByDescending(h => h.TimeOfInsert).First())
                .ToList();

            var productPrices = latestPricesPerSeller
                .GroupBy(h => h.ProductId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderBy(h => h.Price).Select(h => new
                    {
                        h.SellerId,
                        SellerName = h.Seller?.Name ?? "Nepoznata",
                        h.ProductId,
                        ProductName = h.Product?.ProductName?.DisplayName ?? "",
                        h.Price
                    }).ToList()
                );

            // Jeftinija opcija po prodavnici (isti algoritam kao ShoppingController)
            var cheapestPerProduct = productPrices
                .Select(kvp => kvp.Value.First())
                .ToList();

            // Grupiši po prodavnici
            var storeGroups = cheapestPerProduct
                .GroupBy(x => new { x.SellerName, x.SellerId })
                .Select(g =>
                {
                    var loc = GetBestLocation(allLocations, g.Key.SellerId,
                        request.Latitude, request.Longitude);
                    var storeItems = g.Select(x =>
                    {
                        // Nađi koji su korisnici dodali ovaj proizvod
                        var contributors = cartItems
                            .Where(ci => ci.ProductId == x.ProductId)
                            .Select(ci => ci.AddedByUserId)
                            .Distinct()
                            .ToList();

                        return new
                        {
                            x.ProductId,
                            x.ProductName,
                            x.Price,
                            TotalQuantity = cartItems
                                .Where(ci => ci.ProductId == x.ProductId)
                                .Sum(ci => ci.Quantity),
                            Contributors = contributors
                        };
                    }).ToList();

                    return new
                    {
                        g.Key.SellerId,
                        g.Key.SellerName,
                        Items = storeItems,
                        Subtotal = storeItems.Sum(i => i.Price * i.TotalQuantity),
                        Latitude = loc.lat,
                        Longitude = loc.lon,
                        Address = loc.address,
                        // Ako je raspodjela po osobama aktivna, assignuj člana ovoj prodavnici
                        AssignedMember = request.MemberIds != null && request.MemberIds.Any()
                            ? null  // popuni u sledećem koraku
                            : (string?)null
                    };
                })
                .OrderByDescending(g => g.Items.Count)
                .ToList();

            // Raspodjela članova po prodavnicama (round-robin po broju stavki)
            // MemberIds dolazi iz /api/family/members — šalje MAUI
            object? memberAssignment = null;
            if (request.MemberIds != null && request.MemberIds.Any())
            {
                // Pokupi displayName za svaki memberId (regularni + Google korisnici)
                var memberUserIds = request.MemberIds;
                var familyMembersForAssign = await _db.FamilyMembers
                    .AsNoTracking()
                    .Where(m => m.FamilyGroupId == groupId && memberUserIds.Contains(m.UserId))
                    .ToListAsync();
                var memberNameMap = await BuildNameMapAsync(memberUserIds);
                var memberNames = familyMembersForAssign.Select(m => new
                {
                    m.UserId,
                    DisplayName = m.Nickname ?? memberNameMap.GetValueOrDefault(m.UserId, "Korisnik")
                }).ToList();

                // Rasporedi: prodavnica sa najviše stavki → prvom članu, itd.
                var assignment = new List<object>();
                int storeCount = storeGroups.Count;
                for (int i = 0; i < storeCount; i++)
                {
                    var sg = storeGroups[i];
                    var member = i < memberNames.Count ? memberNames[i] : memberNames[i % memberNames.Count];
                    assignment.Add(new
                    {
                        sg.SellerId,
                        sg.SellerName,
                        sg.Subtotal,
                        sg.Latitude,
                        sg.Longitude,
                        sg.Address,
                        sg.Items,
                        AssignedMember = new { member.UserId, member.DisplayName }
                    });
                }
                memberAssignment = assignment;
            }

            // Ukupna uštedina vs. jedna prodavnica
            var cheapestSingleStore = storeGroups
                .Select(sg => new
                {
                    sg.SellerName,
                    Total = productIds
                        .Sum(pid => productPrices.ContainsKey(pid)
                            ? (productPrices[pid].FirstOrDefault(p => p.SellerId == sg.SellerId)?.Price
                                ?? productPrices[pid].First().Price)
                            : 0m)
                })
                .OrderBy(x => x.Total)
                .FirstOrDefault();

            var optimizedTotal = cheapestPerProduct.Sum(x => x.Price);

            decimal savingsVsSingle;
            string savingsBaselineName;
            if (cheapestSingleStore != null && cheapestSingleStore.Total > optimizedTotal)
            {
                savingsVsSingle = cheapestSingleStore.Total - optimizedTotal;
                savingsBaselineName = cheapestSingleStore.SellerName;
            }
            else
            {
                var maxPriceTotal = productPrices.Values
                    .Select(prices => prices.Max(p => p.Price))
                    .Sum();
                savingsVsSingle = maxPriceTotal - optimizedTotal;
                savingsBaselineName = "najskuplja opcija";
            }

            return Ok(new
            {
                StoreGroups = memberAssignment ?? (object)storeGroups,
                OptimizedTotal = Math.Round(optimizedTotal, 2),
                SavingsVsSingleStore = Math.Round(Math.Max(savingsVsSingle, 0), 2),
                CheapestSingleStore = cheapestSingleStore?.SellerName,
                SavingsBaselineName = savingsBaselineName,
                MissingProducts = productIds.Except(productPrices.Keys).ToList()
            });
        }

        // ── helpers ─────────────────────────────────────────────────────────

        private async Task<Dictionary<string, string>> BuildNameMapAsync(List<string> userIds)
        {
            var nameMap = new Dictionary<string, string>();

            var googleIds = userIds.Where(id => !int.TryParse(id, out _)).ToList();
            if (googleIds.Any())
            {
                var googleUsers = await _db.AspNetUsers
                    .AsNoTracking()
                    .Where(u => googleIds.Contains(u.Id))
                    .Select(u => new { u.Id, Name = u.FirstName ?? u.UserName ?? "Korisnik" })
                    .ToListAsync();
                foreach (var u in googleUsers) nameMap[u.Id] = u.Name;
            }

            var intIds = userIds.Where(id => int.TryParse(id, out _)).Select(int.Parse).ToList();
            if (intIds.Any())
            {
                var regularUsers = await _db.Accounts
                    .AsNoTracking()
                    .Where(a => intIds.Contains(a.Id))
                    .Select(a => new { Id = a.Id.ToString(), Name = a.FirstName ?? a.Username ?? "Korisnik" })
                    .ToListAsync();
                foreach (var u in regularUsers) nameMap[u.Id] = u.Name;
            }

            return nameMap;
        }

        // ── helpers (isti kao u ShoppingController) ─────────────────────────

        private (double? lat, double? lon, string? address) GetBestLocation(
            List<StoreDirectoryView> locations, int sellerId,
            double? userLat = null, double? userLon = null)
        {
            var sellerLocs = locations
                .Where(l => l.SellerId == sellerId && l.Latitude.HasValue && l.Longitude.HasValue)
                .ToList();

            if (userLat.HasValue && userLon.HasValue)
            {
                var best = sellerLocs
                    .OrderBy(l => HaversineKm(userLat.Value, userLon.Value,
                        (double)l.Latitude!.Value, (double)l.Longitude!.Value))
                    .FirstOrDefault();
                return ((double?)best?.Latitude, (double?)best?.Longitude, best?.Address);
            }

            var loc = sellerLocs.FirstOrDefault();
            return (loc == null) ? (null, null, null)
                : ((double?)loc.Latitude, (double?)loc.Longitude, loc.Address);
        }

        private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371;
            var dLat = ToRad(lat2 - lat1);
            var dLon = ToRad(lon2 - lon1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        private static double ToRad(double deg) => deg * Math.PI / 180;
    }

    // ── DTOs ────────────────────────────────────────────────────────────────

    public class AddToSharedCartDto
    {
        public int ProductId { get; set; }
        public decimal Quantity { get; set; } = 1;
        public string? Note { get; set; }
    }

    public class UpdateQtyDto
    {
        public decimal Quantity { get; set; }
    }

    public class SyncCartDto
    {
        public List<SyncCartItemDto> Items { get; set; } = new();
    }

    public class SyncCartItemDto
    {
        public int ProductId { get; set; }
        public decimal Quantity { get; set; } = 1;
        public string? Note { get; set; }
    }

    public class FamilyOptimizeRequest
    {
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public double? RadiusKm { get; set; }
        public List<int>? SellerIds { get; set; }
        // Opciono: lista UserId-eva članova koji idu u kupovinu.
        // Ako se preda, svaka prodavnica dobija jednog assignovanog člana.
        public List<string>? MemberIds { get; set; }
    }
}
