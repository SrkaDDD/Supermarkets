using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SUPERMARKETS.Core.Interfaces;
using SUPERMARKETS.Infrastructure.Data;
using SUPERMARKETS.Infrastructure.Data.Models;
using Microsoft.Extensions.Configuration;
using System.Text.Json.Serialization;
using SUPERMARKETS.Api.Services;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;

namespace SUPERMARKETS.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly SupermarketsContext _db;
        private readonly IJwtService _jwt;
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IEmailService _email;

        public AuthController(SupermarketsContext db, IJwtService jwt, IConfiguration config,
            IHttpClientFactory httpClientFactory, IEmailService email)
        {
            _db = db;
            _jwt = jwt;
            _config = config;
            _httpClientFactory = httpClientFactory;
            _email = email;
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

            if (!user.EmailConfirmed)
                return Unauthorized("email_not_confirmed");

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
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
                return BadRequest("Lozinka mora imati najmanje 8 karaktera.");

            if (string.IsNullOrWhiteSpace(request.FirstName) || request.FirstName.Length > 50)
                return BadRequest("Ime mora imati između 1 i 50 karaktera.");

            if (string.IsNullOrWhiteSpace(request.LastName) || request.LastName.Length > 50)
                return BadRequest("Prezime mora imati između 1 i 50 karaktera.");

            if (await _db.Accounts.AnyAsync(u => u.Email == request.Email))
                return BadRequest("Email je već registrovan.");

            if (await _db.Accounts.AnyAsync(u => u.Username == request.Username))
                return BadRequest("Username je već zauzet.");

            var verificationToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");

            var user = new Account
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Username = request.Username,
                Email = request.Email,
                City = request.City ?? "",
                Address = request.Address ?? "",
                Phone = request.Phone,
                Password = BCrypt.Net.BCrypt.HashPassword(request.Password),
                EmailConfirmed = false,
                EmailVerificationToken = verificationToken,
                EmailVerificationTokenExpiry = DateTime.UtcNow.AddHours(24)
            };

            _db.Accounts.Add(user);
            await _db.SaveChangesAsync();

            // Bonus poeni pri registraciji (isplaćuju se pri potvrdi emaila)
            _db.UserPoints.Add(new UserPoints
            {
                AccountId = user.Id,
                Points    = 100,
                Source    = "registration_bonus",
                CreatedAt = DateTime.Now
            });
            await _db.SaveChangesAsync();

            try
            {
                await _email.SendConfirmationEmailAsync(user.Email, user.FirstName, verificationToken);
            }
            catch (Exception ex)
            {
                // Log greška ali ne blokiraj registraciju
                Console.WriteLine($"[EMAIL ERROR] {ex.Message}");
            }

            return Ok(new { requiresConfirmation = true });
        }



        // POST api/auth/google
        [HttpPost("google")]
        [AllowAnonymous]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginDto request)
        {
            try
            {
                // Razmijeni authorization code za tokene
                var tokenRequest = new Dictionary<string, string>
                {
                    ["code"] = request.Code,
                    ["client_id"] = _config["Google:ClientId"]!,
                    ["client_secret"] = _config["Google:ClientSecret"]!,
                    ["redirect_uri"] = "com.cybrdynesystems.napopustu:/oauth2redirect",
                    ["grant_type"] = "authorization_code"
                };

                var httpClient = _httpClientFactory.CreateClient();
                var tokenResponse = await httpClient.PostAsync(
                    "https://oauth2.googleapis.com/token",
                    new FormUrlEncodedContent(tokenRequest));

                if (!tokenResponse.IsSuccessStatusCode)
                    return Unauthorized("Nije moguće dobiti Google token.");

                var tokenJson = await tokenResponse.Content.ReadFromJsonAsync<GoogleTokenResponse>();
                if (tokenJson?.IdToken == null)
                    return Unauthorized("Nevažeći Google odgovor.");

                // Verifikuj ID token
                var settings = new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { _config["Google:ClientId"] }
                };
                var payload = await GoogleJsonWebSignature.ValidateAsync(
                    tokenJson.IdToken, settings);

                // Provjeri da li korisnik postoji
                var user = await _db.AspNetUsers
                    .FirstOrDefaultAsync(u => u.NormalizedEmail == payload.Email.ToUpper());

                if (user == null)
                {
                    user = new AspNetUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        Email = payload.Email,
                        NormalizedEmail = payload.Email.ToUpper(),
                        UserName = payload.Email,
                        NormalizedUserName = payload.Email.ToUpper(),
                        FirstName = payload.GivenName ?? "",
                        LastName = payload.FamilyName ?? "",
                        EmailConfirmed = true,
                        SecurityStamp = Guid.NewGuid().ToString()
                    };
                    _db.AspNetUsers.Add(user);

                    _db.AspNetUserLogins.Add(new AspNetUserLogin
                    {
                        LoginProvider = "Google",
                        ProviderKey = payload.Subject,
                        ProviderDisplayName = "Google",
                        UserId = user.Id
                    });

                    await _db.SaveChangesAsync();

                    // Bonus poeni pri prvoj Google registraciji
                    _db.UserPoints.Add(new UserPoints
                    {
                        GoogleUserId = user.Id,
                        Points       = 100,
                        Source       = "registration_bonus",
                        CreatedAt    = DateTime.Now
                    });
                    await _db.SaveChangesAsync();
                }

                var token = _jwt.GenerateToken(user.Id, user.UserName!, user.Email!);

                return Ok(new
                {
                    token,
                    user = new
                    {
                        Id = user.Id,
                        Username = user.UserName,
                        FirstName = user.FirstName,
                        LastName = user.LastName,
                        Email = user.Email
                    }
                });
            }
            catch (Exception ex)
            {
                return Unauthorized($"Google prijava nije uspjela: {ex.Message}");
            }
        }




        // POST api/auth/google/web — za web app (prima idToken direktno od Google Sign-In buttona)
        [HttpPost("google/web")]
        [AllowAnonymous]
        public async Task<IActionResult> GoogleWebLogin([FromBody] GoogleWebLoginDto request)
        {
            try
            {
                var settings = new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { _config["Google:WebClientId"] }
                };
                var payload = await GoogleJsonWebSignature.ValidateAsync(request.IdToken, settings);

                var user = await _db.AspNetUsers
                    .FirstOrDefaultAsync(u => u.NormalizedEmail == payload.Email.ToUpper());

                if (user == null)
                {
                    user = new AspNetUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        Email = payload.Email,
                        NormalizedEmail = payload.Email.ToUpper(),
                        UserName = payload.Email,
                        NormalizedUserName = payload.Email.ToUpper(),
                        FirstName = payload.GivenName ?? "",
                        LastName = payload.FamilyName ?? "",
                        EmailConfirmed = true,
                        SecurityStamp = Guid.NewGuid().ToString()
                    };
                    _db.AspNetUsers.Add(user);
                    _db.AspNetUserLogins.Add(new AspNetUserLogin
                    {
                        LoginProvider = "Google",
                        ProviderKey = payload.Subject,
                        ProviderDisplayName = "Google",
                        UserId = user.Id
                    });
                    await _db.SaveChangesAsync();

                    _db.UserPoints.Add(new UserPoints
                    {
                        GoogleUserId = user.Id,
                        Points = 100,
                        Source = "registration_bonus",
                        CreatedAt = DateTime.Now
                    });
                    await _db.SaveChangesAsync();
                }

                var token = _jwt.GenerateToken(user.Id, user.UserName!, user.Email!);

                return Ok(new
                {
                    token,
                    isGoogle = true,
                    user = new
                    {
                        user.Id,
                        Username = user.UserName,
                        user.FirstName,
                        user.LastName,
                        user.Email
                    }
                });
            }
            catch (Exception ex)
            {
                return Unauthorized($"Google prijava nije uspjela: {ex.Message}");
            }
        }

        // GET api/auth/confirm-email?token=xxx
        [HttpGet("confirm-email")]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail([FromQuery] string token)
        {
            var user = await _db.Accounts.FirstOrDefaultAsync(a =>
                a.EmailVerificationToken == token &&
                a.EmailVerificationTokenExpiry > DateTime.UtcNow);

            if (user == null)
                return Content(@"<!DOCTYPE html>
<html><head><meta charset=""utf-8""><title>Potvrda emaila</title>
<style>body{font-family:Arial,sans-serif;text-align:center;padding:60px;}</style></head>
<body>
  <h2 style=""color:#E63946;"">Link je nevažeći ili istekao</h2>
  <p>Ovaj link je već iskorišten ili je istekao (važi 24h od registracije).</p>
  <p>Otvori aplikaciju i zatraži novi link za potvrdu.</p>
</body></html>", "text/html");

            user.EmailConfirmed = true;
            user.EmailVerificationToken = null;
            user.EmailVerificationTokenExpiry = null;
            await _db.SaveChangesAsync();

            return Content(@"<!DOCTYPE html>
<html><head><meta charset=""utf-8""><title>Email potvrđen</title>
<style>body{font-family:Arial,sans-serif;text-align:center;padding:60px;}</style></head>
<body>
  <h2 style=""color:#E63946;"">Email uspješno potvrđen!</h2>
  <p>Tvoj nalog je aktiviran. Možeš se sada prijaviti u aplikaciju.</p>
  <p style=""color:#666;"">napopustu.me</p>
</body></html>", "text/html");
        }

        // POST api/auth/resend-confirmation
        [HttpPost("resend-confirmation")]
        [AllowAnonymous]
        public async Task<IActionResult> ResendConfirmation([FromBody] ResendConfirmationDto request)
        {
            var user = await _db.Accounts.FirstOrDefaultAsync(a => a.Email == request.Email);
            if (user == null || user.EmailConfirmed)
                return Ok(); // ne otkrivamo da li email postoji

            var newToken = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
            user.EmailVerificationToken = newToken;
            user.EmailVerificationTokenExpiry = DateTime.UtcNow.AddHours(24);
            await _db.SaveChangesAsync();

            try
            {
                await _email.SendConfirmationEmailAsync(user.Email, user.FirstName, newToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EMAIL ERROR] {ex.Message}");
            }

            return Ok();
        }

        // POST api/auth/apple
        [HttpPost("apple")]
        [AllowAnonymous]
        public async Task<IActionResult> AppleLogin([FromBody] AppleLoginDto request)
        {
            try
            {
                var httpClient = _httpClientFactory.CreateClient();
                var jwksJson = await httpClient.GetStringAsync("https://appleid.apple.com/auth/keys");
                var jwks = new JsonWebKeySet(jwksJson);

                var tokenHandler = new JsonWebTokenHandler();
                var validationParams = new TokenValidationParameters
                {
                    ValidIssuer = "https://appleid.apple.com",
                    ValidAudience = "com.cybrdynesystems.napopustu",
                    IssuerSigningKeys = jwks.Keys,
                    ValidateLifetime = true
                };

                var result = await tokenHandler.ValidateTokenAsync(request.IdentityToken, validationParams);
                if (!result.IsValid)
                    return Unauthorized("Apple token nije validan.");

                var sub = result.Claims.TryGetValue("sub", out var subVal) ? subVal?.ToString() : null;
                if (string.IsNullOrEmpty(sub))
                    return Unauthorized("Nema sub claim-a.");

                var tokenEmail = result.Claims.TryGetValue("email", out var emailVal) ? emailVal?.ToString() : null;
                var email = !string.IsNullOrEmpty(tokenEmail) ? tokenEmail : request.Email;

                var existingLogin = await _db.AspNetUserLogins
                    .FirstOrDefaultAsync(l => l.LoginProvider == "Apple" && l.ProviderKey == sub);

                AspNetUser user;
                if (existingLogin != null)
                {
                    user = await _db.AspNetUsers.FirstAsync(u => u.Id == existingLogin.UserId);
                }
                else
                {
                    user = !string.IsNullOrEmpty(email)
                        ? await _db.AspNetUsers.FirstOrDefaultAsync(u => u.NormalizedEmail == email.ToUpper())
                        : null!;

                    if (user == null)
                    {
                        var resolvedEmail = !string.IsNullOrEmpty(email)
                            ? email : $"{sub}@privaterelay.appleid.com";
                        user = new AspNetUser
                        {
                            Id = Guid.NewGuid().ToString(),
                            Email = resolvedEmail,
                            NormalizedEmail = resolvedEmail.ToUpper(),
                            UserName = resolvedEmail,
                            NormalizedUserName = resolvedEmail.ToUpper(),
                            FirstName = request.GivenName ?? "",
                            LastName = request.FamilyName ?? "",
                            EmailConfirmed = true,
                            SecurityStamp = Guid.NewGuid().ToString()
                        };
                        _db.AspNetUsers.Add(user);
                        await _db.SaveChangesAsync();

                        _db.UserPoints.Add(new UserPoints
                        {
                            GoogleUserId = user.Id,
                            Points = 100,
                            Source = "registration_bonus",
                            CreatedAt = DateTime.Now
                        });
                    }

                    _db.AspNetUserLogins.Add(new AspNetUserLogin
                    {
                        LoginProvider = "Apple",
                        ProviderKey = sub,
                        ProviderDisplayName = "Apple",
                        UserId = user.Id
                    });
                    await _db.SaveChangesAsync();
                }

                var token = _jwt.GenerateToken(user.Id, user.UserName!, user.Email!);
                return Ok(new
                {
                    token,
                    user = new
                    {
                        user.Id,
                        Username = user.UserName,
                        user.FirstName,
                        user.LastName,
                        user.Email
                    }
                });
            }
            catch (Exception ex)
            {
                return Unauthorized($"Apple prijava nije uspjela: {ex.Message}");
            }
        }

        [HttpGet("google/callback")]
        [AllowAnonymous]
        public async Task<IActionResult> GoogleCallback([FromQuery] string code,
                                                 [FromQuery] string? error)
        {
            if (!string.IsNullOrEmpty(error))
                return Redirect($"com.cybrdynesystems.napopustu://oauth?error={error}");

            try
            {
                var httpClient = _httpClientFactory.CreateClient();
                var tokenRequest = new Dictionary<string, string>
                {
                    ["code"] = code,
                    ["client_id"] = _config["Google:WebClientId"]!,
                    ["client_secret"] = _config["Google:ClientSecret"]!,
                    ["redirect_uri"] = "https://api.napopustu.me/api/auth/google/callback",
                    ["grant_type"] = "authorization_code"
                };

                var tokenResponse = await httpClient.PostAsync(
                                    "https://oauth2.googleapis.com/token",
                                    new FormUrlEncodedContent(tokenRequest));

                if (!tokenResponse.IsSuccessStatusCode)
                {
                    var errorBody = await tokenResponse.Content.ReadAsStringAsync();
                    var encoded = Uri.EscapeDataString(errorBody[..Math.Min(errorBody.Length, 200)]);
                    return Redirect($"com.cybrdynesystems.napopustu://oauth?error=token_failed&detail={encoded}");
                }

                var tokenJson = await tokenResponse.Content
                    .ReadFromJsonAsync<GoogleTokenResponse>();

                if (tokenJson?.IdToken == null)
                    return Redirect("com.cybrdynesystems.napopustu://oauth?error=no_token");

                var settings = new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] {
                                         _config["Google:AndroidClientId"]!,
                                         _config["Google:WebClientId"]!
                                     }
                };
                var payload = await GoogleJsonWebSignature.ValidateAsync(
                    tokenJson.IdToken, settings);

                var user = await _db.AspNetUsers
                    .FirstOrDefaultAsync(u => u.NormalizedEmail == payload.Email.ToUpper());

                if (user == null)
                {
                    user = new AspNetUser
                    {
                        Id = Guid.NewGuid().ToString(),
                        Email = payload.Email,
                        NormalizedEmail = payload.Email.ToUpper(),
                        UserName = payload.Email,
                        NormalizedUserName = payload.Email.ToUpper(),
                        FirstName = payload.GivenName ?? "",
                        LastName = payload.FamilyName ?? "",
                        EmailConfirmed = true,
                        SecurityStamp = Guid.NewGuid().ToString()
                    };
                    _db.AspNetUsers.Add(user);
                    _db.AspNetUserLogins.Add(new AspNetUserLogin
                    {
                        LoginProvider = "Google",
                        ProviderKey = payload.Subject,
                        ProviderDisplayName = "Google",
                        UserId = user.Id
                    });
                    await _db.SaveChangesAsync();
                }

                var jwt = _jwt.GenerateToken(user.Id, user.UserName!, user.Email!);

                var state = Request.Query["state"].ToString();
                return Redirect($"com.cybrdynesystems.napopustu://oauth?token={jwt}&firstName={Uri.EscapeDataString(user.FirstName ?? "")}&pending={Uri.EscapeDataString(state)}");
            }
            catch (Exception ex)
            {
                return Redirect($"com.cybrdynesystems.napopustu://oauth?error={Uri.EscapeDataString(ex.Message)}");
            }
        }



    }


    public class GoogleLoginDto
    {
        public string Code { get; set; } = null!;
    }

    public class GoogleWebLoginDto
    {
        public string IdToken { get; set; } = null!;
    }

    public class GoogleTokenResponse
    {
        [JsonPropertyName("id_token")]
        public string? IdToken { get; set; }

        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }
    }

    public class AppleLoginDto
    {
        public string IdentityToken { get; set; } = null!;
        public string? Email { get; set; }
        public string? GivenName { get; set; }
        public string? FamilyName { get; set; }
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

    public class ResendConfirmationDto
    {
        public string Email { get; set; } = null!;
    }
}