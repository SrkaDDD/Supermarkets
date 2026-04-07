using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SUPERMARKETS.Web.Services;

namespace SUPERMARKETS.Web.Controllers;

public class MemberController : Controller
{
    private readonly ApiClient _api;
    private readonly IConfiguration _config;

    public MemberController(ApiClient api, IConfiguration config)
    {
        _api = api;
        _config = config;
    }

    // ─── LOGIN ────────────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;
        ViewData["Layout"] = "_ConsumerLayout";
        ViewBag.GoogleClientId = _config["Google:WebClientId"] ?? "";
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        ViewData["Layout"] = "_ConsumerLayout";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            ViewData["Error"] = "Unesite email i lozinku.";
            return View();
        }

        var result = await _api.LoginAsync(email, password);

        if (result?.Token == null)
        {
            ViewData["Error"] = "Pogrešan email ili lozinka.";
            return View();
        }

        await SignInUser(result.Token, result.Email!, result.FullName ?? result.Email!, result.IsGoogle);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    // ─── REGISTER ─────────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["Layout"] = "_ConsumerLayout";
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string name, string email, string password, string confirmPassword)
    {
        ViewData["Layout"] = "_ConsumerLayout";

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            ViewData["Error"] = "Popunite sva polja.";
            return View();
        }

        if (password != confirmPassword)
        {
            ViewData["Error"] = "Lozinke se ne podudaraju.";
            return View();
        }

        if (password.Length < 6)
        {
            ViewData["Error"] = "Lozinka mora imati najmanje 6 znakova.";
            return View();
        }

        var result = await _api.RegisterAsync(email, password, name);

        if (result?.Token == null)
        {
            ViewData["Error"] = "Registracija nije uspjela. Možda email već postoji.";
            return View();
        }

        await SignInUser(result.Token, result.Email!, result.FullName ?? name, false);
        return RedirectToAction("Index", "Home");
    }

    // ─── GOOGLE LOGIN ─────────────────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GoogleLogin(string idToken)
    {
        if (string.IsNullOrWhiteSpace(idToken))
            return RedirectToAction("Login");

        var result = await _api.GoogleLoginAsync(idToken);

        if (result?.Token == null)
        {
            TempData["Error"] = "Google prijava nije uspjela.";
            return RedirectToAction("Login");
        }

        await SignInUser(result.Token, result.Email!, result.FullName ?? result.Email!, true);
        return RedirectToAction("Index", "Home");
    }

    // ─── LOGOUT ───────────────────────────────────────────────────────────────

    public async Task<IActionResult> Logout()
    {
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // ─── Helper ───────────────────────────────────────────────────────────────

    private async Task SignInUser(string jwt, string email, string name, bool isGoogle)
    {
        HttpContext.Session.SetString("jwt", jwt);

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, name),
            new(ClaimTypes.Email, email),
            new("auth_provider", isGoogle ? "google" : "local"),
            new("api_jwt", jwt)   // survives session loss / server restarts
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30)
            });
    }
}
