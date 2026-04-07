using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UserController : ControllerBase
    {
        private readonly SupermarketsContext _db;

        public UserController(SupermarketsContext db) => _db = db;

        private bool IsGoogle() => User.FindFirst("auth_provider")?.Value == "google";
        private string? ClaimId() => User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        private int? AccountId() => int.TryParse(ClaimId(), out var id) ? id : (int?)null;
        private string? GoogleId() => IsGoogle() ? ClaimId() : null;

        // ── Profil ──────────────────────────────────────────────────────────────

        // GET api/user/profile
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            if (IsGoogle())
            {
                var gid = GoogleId();
                var gu = await _db.AspNetUsers.FirstOrDefaultAsync(u => u.Id == gid);
                if (gu == null) return NotFound();
                return Ok(new
                {
                    FirstName   = gu.FirstName,
                    LastName    = gu.LastName,
                    Email       = gu.Email,
                    Phone       = gu.PhoneNumber,
                    Address     = gu.Address,
                    City        = gu.City,
                    PostalCode  = gu.PostalCode,
                    DateOfBirth = gu.DateOfBirth?.ToString("yyyy-MM-dd")
                });
            }
            else
            {
                var acc = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == AccountId());
                if (acc == null) return NotFound();
                return Ok(new
                {
                    FirstName   = acc.FirstName,
                    LastName    = acc.LastName,
                    Email       = acc.Email,
                    Phone       = acc.Phone,
                    Address     = acc.Address,
                    City        = acc.City,
                    PostalCode  = acc.PostalCode,
                    DateOfBirth = acc.DateOfBirth?.ToString("yyyy-MM-dd")
                });
            }
        }

        // PUT api/user/profile
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
        {
            if (IsGoogle())
            {
                var gu = await _db.AspNetUsers.FirstOrDefaultAsync(u => u.Id == GoogleId());
                if (gu == null) return NotFound();
                gu.FirstName   = dto.FirstName  ?? gu.FirstName;
                gu.LastName    = dto.LastName;
                gu.PhoneNumber = dto.Phone;
                gu.Address     = dto.Address;
                gu.City        = dto.City;
                gu.PostalCode  = dto.PostalCode;
                if (DateOnly.TryParse(dto.DateOfBirth, out var dob))
                    gu.DateOfBirth = dob;
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
            else
            {
                var acc = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == AccountId());
                if (acc == null) return NotFound();
                acc.FirstName  = dto.FirstName ?? acc.FirstName;
                acc.LastName   = dto.LastName  ?? acc.LastName;
                acc.Phone      = dto.Phone;
                acc.Address    = dto.Address   ?? acc.Address;
                acc.City       = dto.City      ?? acc.City;
                acc.PostalCode = dto.PostalCode;
                if (DateOnly.TryParse(dto.DateOfBirth, out var dob))
                    acc.DateOfBirth = dob;
                await _db.SaveChangesAsync();
                return Ok(new { success = true });
            }
        }

        // ── Zdravlje ────────────────────────────────────────────────────────────

        // GET api/user/health
        [HttpGet("health")]
        public async Task<IActionResult> GetHealth()
        {
            var profile = IsGoogle()
                ? await _db.UserHealthProfiles.FirstOrDefaultAsync(h => h.GoogleUserId == GoogleId())
                : await _db.UserHealthProfiles.FirstOrDefaultAsync(h => h.AccountId == AccountId());

            if (profile == null)
                return Ok(new UserHealthDto()); // Prazan profil

            return Ok(new UserHealthDto
            {
                HasDiabetes         = profile.HasDiabetes,
                IsVegetarian        = profile.IsVegetarian,
                IsVegan             = profile.IsVegan,
                IsLactoseIntolerant = profile.IsLactoseIntolerant,
                IsGlutenIntolerant  = profile.IsGlutenIntolerant,
                Allergies           = profile.Allergies,
                DietaryNotes        = profile.DietaryNotes
            });
        }

        // PUT api/user/health
        [HttpPut("health")]
        public async Task<IActionResult> UpdateHealth([FromBody] UserHealthDto dto)
        {
            var profile = IsGoogle()
                ? await _db.UserHealthProfiles.FirstOrDefaultAsync(h => h.GoogleUserId == GoogleId())
                : await _db.UserHealthProfiles.FirstOrDefaultAsync(h => h.AccountId == AccountId());

            if (profile == null)
            {
                profile = new UserHealthProfile
                {
                    AccountId    = IsGoogle() ? null : AccountId(),
                    GoogleUserId = IsGoogle() ? GoogleId() : null
                };
                _db.UserHealthProfiles.Add(profile);
            }

            profile.HasDiabetes         = dto.HasDiabetes;
            profile.IsVegetarian        = dto.IsVegetarian;
            profile.IsVegan             = dto.IsVegan;
            profile.IsLactoseIntolerant = dto.IsLactoseIntolerant;
            profile.IsGlutenIntolerant  = dto.IsGlutenIntolerant;
            profile.Allergies           = dto.Allergies;
            profile.DietaryNotes        = dto.DietaryNotes;
            profile.UpdatedAt           = DateTime.Now;

            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }

        // ── Poeni ───────────────────────────────────────────────────────────────

        // GET api/user/points
        [HttpGet("points")]
        public async Task<IActionResult> GetPoints()
        {
            var query = IsGoogle()
                ? _db.UserPoints.Where(p => p.GoogleUserId == GoogleId())
                : _db.UserPoints.Where(p => p.AccountId == AccountId());

            var total = await query.SumAsync(p => p.Points);
            var history = await query
                .OrderByDescending(p => p.CreatedAt)
                .Take(20)
                .Select(p => new
                {
                    p.Points,
                    p.Source,
                    p.ReferenceId,
                    p.CreatedAt
                })
                .ToListAsync();

            return Ok(new { total, history });
        }

        // POST api/user/deduct-points
        // Body: { amount: int, reason: string }
        // Vraća: { success, newTotal, message }
        [HttpPost("deduct-points")]
        public async Task<IActionResult> DeductPoints([FromBody] DeductPointsDto dto)
        {
            if (dto.Amount <= 0)
                return BadRequest(new { success = false, message = "Iznos mora biti pozitivan." });

            var query = IsGoogle()
                ? _db.UserPoints.Where(p => p.GoogleUserId == GoogleId())
                : _db.UserPoints.Where(p => p.AccountId == AccountId());

            var total = await query.SumAsync(p => p.Points);

            if (total < dto.Amount)
                return BadRequest(new { success = false, message = $"Nedovoljno poena. Imaš {total}, trebaš {dto.Amount}." });

            _db.UserPoints.Add(new UserPoints
            {
                AccountId    = IsGoogle() ? null : AccountId(),
                GoogleUserId = IsGoogle() ? GoogleId() : null,
                Points       = -dto.Amount,
                Source       = dto.Reason ?? "chef_usage",
                CreatedAt    = DateTime.Now
            });

            await _db.SaveChangesAsync();
            return Ok(new { success = true, newTotal = total - dto.Amount });
        }

        // ── Istorija kupovina ────────────────────────────────────────────────────

        // GET api/user/receipts
        [HttpGet("receipts")]
        public async Task<IActionResult> GetReceipts()
        {
            var receipts = IsGoogle()
                ? await _db.ScannedReceipts
                    .Where(r => r.GoogleUserId == GoogleId())
                    .OrderByDescending(r => r.ScannedAt)
                    .Take(50)
                    .ToListAsync()
                : await _db.ScannedReceipts
                    .Where(r => r.UserId == ClaimId())
                    .OrderByDescending(r => r.ScannedAt)
                    .Take(50)
                    .ToListAsync();

            var result = receipts.Select(r => new
            {
                r.Id,
                r.Iic,
                r.SellerName,
                r.ItemCount,
                r.TotalAmount,
                r.ScannedAt
            });

            return Ok(result);
        }

        // GET api/user/receipts/{iic}/items  — stavke sa tog računa
        [HttpGet("receipts/{iic}/items")]
        public async Task<IActionResult> GetReceiptItems(string iic)
        {
            var receipt = await _db.ScannedReceipts
                .FirstOrDefaultAsync(r => r.Iic == iic);
            if (receipt == null) return NotFound();

            var items = await _db.UnmatchedReceiptItems
                .Where(u => u.ReceiptIic == iic)
                .OrderBy(u => u.Id)
                .Select(u => new
                {
                    Naziv          = u.NazivStavke,
                    CijenaPoKomadu = u.CijenaPoKomadu,
                    CijenaUkupno   = u.CijenaUkupno,
                    Kolicina       = u.Kolicina,
                    JedinicaMjere  = u.JedinicaMjere,
                    IsMatched      = u.IsMatched
                })
                .ToListAsync();

            return Ok(new
            {
                Iic        = iic,
                SellerName = receipt.SellerName,
                ScannedAt  = receipt.ScannedAt,
                ItemCount  = receipt.ItemCount,
                TotalAmount = receipt.TotalAmount,
                Items      = items
            });
        }

        // DELETE api/user/me
        [HttpDelete("me")]
        public async Task<IActionResult> DeleteAccount()
        {
            if (IsGoogle())
            {
                var gid = GoogleId();
                var user = await _db.AspNetUsers.FirstOrDefaultAsync(u => u.Id == gid);
                if (user == null) return NotFound();

                // Remove related data
                var logins = _db.AspNetUserLogins.Where(l => l.UserId == gid);
                _db.AspNetUserLogins.RemoveRange(logins);

                var points = _db.UserPoints.Where(p => p.GoogleUserId == gid);
                _db.UserPoints.RemoveRange(points);

                _db.AspNetUsers.Remove(user);
                await _db.SaveChangesAsync();
            }
            else
            {
                var accId = AccountId();
                var acc = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == accId);
                if (acc == null) return NotFound();

                var points = _db.UserPoints.Where(p => p.AccountId == accId);
                _db.UserPoints.RemoveRange(points);

                _db.Accounts.Remove(acc);
                await _db.SaveChangesAsync();
            }

            return NoContent();
        }
    }

    public class DeductPointsDto
    {
        public int     Amount { get; set; }
        public string? Reason { get; set; }
    }

    public class UpdateProfileDto
    {
        public string? FirstName   { get; set; }
        public string? LastName    { get; set; }
        public string? Phone       { get; set; }
        public string? Address     { get; set; }
        public string? City        { get; set; }
        public string? PostalCode  { get; set; }
        public string? DateOfBirth { get; set; }
    }

    public class UserHealthDto
    {
        public bool    HasDiabetes         { get; set; }
        public bool    IsVegetarian        { get; set; }
        public bool    IsVegan             { get; set; }
        public bool    IsLactoseIntolerant { get; set; }
        public bool    IsGlutenIntolerant  { get; set; }
        public string? Allergies           { get; set; }
        public string? DietaryNotes        { get; set; }
    }
}
