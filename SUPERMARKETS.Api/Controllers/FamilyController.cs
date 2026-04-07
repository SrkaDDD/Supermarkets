using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;
using System.Security.Claims;
using System.Security.Cryptography;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FamilyController : ControllerBase
    {
        private readonly SupermarketsContext _db;

        public FamilyController(SupermarketsContext db)
        {
            _db = db;
        }

        // ── helpers ─────────────────────────────────────────────────────────

        // Izvlačimo UserId iz JWT tokena — radi i za Google i za email login
        // jer oba prolaze kroz _jwt.GenerateToken(user.Id, ...)
        private string CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? throw new UnauthorizedAccessException("Nema korisničkog ID-a u tokenu.");

        private static string GenerateInviteCode()
        {
            // 8 alfanumeričkih karaktera, case-insensitive friendly
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var bytes = RandomNumberGenerator.GetBytes(8);
            return new string(bytes.Select(b => chars[b % chars.Length]).ToArray());
        }

        // Provjeri da li je korisnik član određene grupe (owner ili member)
        private async Task<FamilyMember?> GetMembershipAsync(string userId) =>
            await _db.FamilyMembers
                .Include(m => m.FamilyGroup)
                .FirstOrDefaultAsync(m => m.UserId == userId);

        // Učitaj display name za listu userId-eva iz oba tipa korisnika:
        // int ID → Account tabela (regularni), GUID string → AspNetUsers (Google)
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

        // ── POST /api/family/create ──────────────────────────────────────────
        // Kreira novu familijsku grupu i automatski dodaje kreatora kao vlasnika
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] CreateFamilyDto dto)
        {
            var userId = CurrentUserId;

            // Korisnik već pripada nekoj grupi?
            var existing = await _db.FamilyMembers.AnyAsync(m => m.UserId == userId);
            if (existing)
                return BadRequest("Već si član familijske grupe. Napusti je prije nego što napraviš novu.");

            // Generiši invite code koji je sigurno jedinstven
            string code;
            do { code = GenerateInviteCode(); }
            while (await _db.FamilyGroups.AnyAsync(g => g.InviteCode == code));

            var group = new FamilyGroup
            {
                Name = dto.Name.Trim(),
                OwnerId = userId,
                InviteCode = code,
                IsActive = true
            };
            _db.FamilyGroups.Add(group);
            await _db.SaveChangesAsync();

            // Vlasnik je automatski i prvi član sa role='owner'
            _db.FamilyMembers.Add(new FamilyMember
            {
                FamilyGroupId = group.Id,
                UserId = userId,
                Nickname = dto.Nickname?.Trim(),
                Role = "owner"
            });
            await _db.SaveChangesAsync();

            return Ok(new
            {
                group.Id,
                group.Name,
                group.InviteCode,
                group.CreatedAt
            });
        }

        // ── POST /api/family/join/{code} ─────────────────────────────────────
        // Pridruži se grupi pomoću invite koda
        [HttpPost("join/{code}")]
        public async Task<IActionResult> Join(string code, [FromBody] JoinFamilyDto? dto)
        {
            var userId = CurrentUserId;

            // Korisnik već negdje pripada?
            var existing = await _db.FamilyMembers.AnyAsync(m => m.UserId == userId);
            if (existing)
                return BadRequest("Već si član familijske grupe. Napusti je prije nego što se pridružiš novoj.");

            var group = await _db.FamilyGroups
                .FirstOrDefaultAsync(g => g.InviteCode == code.ToUpper() && g.IsActive);
            if (group == null)
                return NotFound("Invite kod nije pronađen ili je grupa neaktivna.");

            // Provjeri limit članova (opcionalno — postavi na što god ti odgovara)
            var memberCount = await _db.FamilyMembers.CountAsync(m => m.FamilyGroupId == group.Id);
            if (memberCount >= 10)
                return BadRequest("Familijska grupa je popunjena (max 10 članova).");

            _db.FamilyMembers.Add(new FamilyMember
            {
                FamilyGroupId = group.Id,
                UserId = userId,
                Nickname = dto?.Nickname?.Trim(),
                Role = "member"
            });
            await _db.SaveChangesAsync();

            return Ok(new
            {
                group.Id,
                group.Name,
                group.InviteCode
            });
        }

        // ── GET /api/family/my ───────────────────────────────────────────────
        // Vrati grupu i sve članove za trenutnog korisnika
        [HttpGet("my")]
        public async Task<IActionResult> GetMyFamily()
        {
            var userId = CurrentUserId;

            var membership = await GetMembershipAsync(userId);
            if (membership == null)
                return NotFound("Nisi član nijedne familijske grupe.");

            var group = membership.FamilyGroup!;

            var familyMembers = await _db.FamilyMembers
                .Where(m => m.FamilyGroupId == group.Id)
                .OrderBy(m => m.JoinedAt)
                .ToListAsync();

            var memberUserIds = familyMembers.Select(m => m.UserId).Distinct().ToList();
            var nameMap = await BuildNameMapAsync(memberUserIds);

            var members = familyMembers.Select(m => new
            {
                m.Id,
                m.UserId,
                m.Role,
                m.JoinedAt,
                DisplayName = m.Nickname ?? nameMap.GetValueOrDefault(m.UserId, "Korisnik")
            }).ToList();

            return Ok(new
            {
                group.Id,
                group.Name,
                group.InviteCode,
                group.CreatedAt,
                IsOwner = group.OwnerId == userId,
                MyRole = membership.Role,
                Members = members
            });
        }

        // ── GET /api/family/members ──────────────────────────────────────────
        // Samo lista članova (za dropdown u UI)
        [HttpGet("members")]
        public async Task<IActionResult> GetMembers()
        {
            var userId = CurrentUserId;
            var membership = await GetMembershipAsync(userId);
            if (membership == null)
                return NotFound("Nisi član nijedne familijske grupe.");

            var familyMembers = await _db.FamilyMembers
                .Where(m => m.FamilyGroupId == membership.FamilyGroupId)
                .ToListAsync();

            var memberUserIds = familyMembers.Select(m => m.UserId).Distinct().ToList();
            var nameMap = await BuildNameMapAsync(memberUserIds);

            var members = familyMembers.Select(m => new
            {
                m.UserId,
                m.Role,
                DisplayName = m.Nickname ?? nameMap.GetValueOrDefault(m.UserId, "Korisnik")
            }).ToList();

            return Ok(members);
        }

        // ── PATCH /api/family/nickname ───────────────────────────────────────
        // Promijeni nadimak unutar grupe
        [HttpPatch("nickname")]
        public async Task<IActionResult> SetNickname([FromBody] SetNicknameDto dto)
        {
            var userId = CurrentUserId;
            var member = await _db.FamilyMembers.FirstOrDefaultAsync(m => m.UserId == userId);
            if (member == null)
                return NotFound("Nisi član nijedne grupe.");

            member.Nickname = dto.Nickname?.Trim();
            await _db.SaveChangesAsync();
            return Ok();
        }

        // ── POST /api/family/refresh-code ────────────────────────────────────
        // Vlasnik može regenerisati invite kod (npr. ako je procurio)
        [HttpPost("refresh-code")]
        public async Task<IActionResult> RefreshInviteCode()
        {
            var userId = CurrentUserId;
            var group = await _db.FamilyGroups.FirstOrDefaultAsync(g => g.OwnerId == userId && g.IsActive);
            if (group == null)
                return Forbid();

            string code;
            do { code = GenerateInviteCode(); }
            while (await _db.FamilyGroups.AnyAsync(g => g.InviteCode == code));

            group.InviteCode = code;
            await _db.SaveChangesAsync();

            return Ok(new { InviteCode = code });
        }

        // ── DELETE /api/family/kick/{userId} ─────────────────────────────────
        // Vlasnik izbacuje člana iz grupe
        [HttpDelete("kick/{targetUserId}")]
        public async Task<IActionResult> Kick(string targetUserId)
        {
            var userId = CurrentUserId;

            // Provjeri da je current user vlasnik grupe
            var group = await _db.FamilyGroups.FirstOrDefaultAsync(g => g.OwnerId == userId && g.IsActive);
            if (group == null)
                return Forbid();

            // Ne može da kickuje sebe
            if (targetUserId == userId)
                return BadRequest("Ne možeš sebe izbaciti iz grupe. Koristi /leave da napustiš grupu ili /disband da je ugasiš.");

            var member = await _db.FamilyMembers
                .FirstOrDefaultAsync(m => m.FamilyGroupId == group.Id && m.UserId == targetUserId);
            if (member == null)
                return NotFound("Korisnik nije član ove grupe.");

            _db.FamilyMembers.Remove(member);
            await _db.SaveChangesAsync();

            return Ok();
        }

        // ── DELETE /api/family/leave ─────────────────────────────────────────
        // Korisnik sam napušta grupu.
        // Ako je vlasnik jedini koji ostaje — pozovi /disband umjesto /leave.
        [HttpDelete("leave")]
        public async Task<IActionResult> Leave()
        {
            var userId = CurrentUserId;
            var membership = await GetMembershipAsync(userId);
            if (membership == null)
                return NotFound("Nisi član nijedne grupe.");

            // Vlasnik ne može da napusti grupu dok ima drugi članovi
            if (membership.Role == "owner")
            {
                var otherMembers = await _db.FamilyMembers
                    .CountAsync(m => m.FamilyGroupId == membership.FamilyGroupId && m.UserId != userId);
                if (otherMembers > 0)
                    return BadRequest("Vlasnik ne može napustiti grupu dok ima drugi članovi. Prvo ih izbaci ili prebaci vlasništvo.");
            }

            _db.FamilyMembers.Remove(membership);
            await _db.SaveChangesAsync();
            return Ok();
        }

        // ── DELETE /api/family/disband ───────────────────────────────────────
        // Vlasnik gasi cijelu grupu (briše sve — cascade uklanja i SharedCartItems)
        [HttpDelete("disband")]
        public async Task<IActionResult> Disband()
        {
            var userId = CurrentUserId;
            var group = await _db.FamilyGroups.FirstOrDefaultAsync(g => g.OwnerId == userId && g.IsActive);
            if (group == null)
                return Forbid();

            group.IsActive = false;

            // Obriši sve članove — SharedCartItems se brišu CASCADE na nivou FK
            var members = await _db.FamilyMembers
                .Where(m => m.FamilyGroupId == group.Id)
                .ToListAsync();
            _db.FamilyMembers.RemoveRange(members);

            await _db.SaveChangesAsync();
            return Ok();
        }
    }

    // ── DTOs ────────────────────────────────────────────────────────────────
    public class CreateFamilyDto
    {
        public string Name { get; set; } = null!;
        public string? Nickname { get; set; }
    }

    public class JoinFamilyDto
    {
        public string? Nickname { get; set; }
    }

    public class SetNicknameDto
    {
        public string? Nickname { get; set; }
    }
}
