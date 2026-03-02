using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Core.Interfaces;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly SupermarketsContext _db;
        private readonly IJwtService _jwt;

        public AuthController(SupermarketsContext db, IJwtService jwt)
        {
            _db = db;
            _jwt = jwt;
        }

        // POST api/auth/login
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Email i lozinka su obavezni.");

            var user = await _db.Accounts
                .FirstOrDefaultAsync(u => u.Email == request.Email);

            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
                return Unauthorized("Pogrešan email ili lozinka.");

            var token = _jwt.GenerateToken(user.Id, user.Username, user.Email);

            return Ok(new
            {
                token,
                user = new
                {
                    user.Id,
                    user.Username,
                    user.FirstName,
                    user.LastName,
                    user.Email,
                    user.City
                }
            });
        }

        // POST api/auth/register
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
        {
            if (await _db.Accounts.AnyAsync(u => u.Email == request.Email))
                return BadRequest("Email je već registrovan.");

            if (await _db.Accounts.AnyAsync(u => u.Username == request.Username))
                return BadRequest("Username je već zauzet.");

            var user = new Account
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Username = request.Username,
                Email = request.Email,
                City = request.City ?? "",
                Address = request.Address ?? "",
                Phone = request.Phone,
                Password = BCrypt.Net.BCrypt.HashPassword(request.Password)
            };

            _db.Accounts.Add(user);
            await _db.SaveChangesAsync();

            var token = _jwt.GenerateToken(user.Id, user.Username, user.Email);

            return Ok(new
            {
                token,
                user = new
                {
                    user.Id,
                    user.Username,
                    user.FirstName,
                    user.LastName,
                    user.Email,
                    user.City
                }
            });
        }
    }

    public class LoginRequestDto
    {
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
    }

    public class RegisterRequestDto
    {
        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Username { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
        public string? Phone { get; set; }
        public string? City { get; set; }
        public string? Address { get; set; }
    }
}