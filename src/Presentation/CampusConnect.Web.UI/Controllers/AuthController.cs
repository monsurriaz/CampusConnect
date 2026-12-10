using System.Security.Claims;
using CampusConnect.Web.UI.Models.Auth;
using CampusConnect.Web.UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusConnect.Web.UI.Controllers;

[Route("auth")]
public sealed class AuthController(AuthenticationApiClient authenticationApiClient) : Controller
{
    [AllowAnonymous]
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null, bool sessionExpired = false, bool signInRequired = false)
    {
        if (sessionExpired) ViewData["SessionExpired"] = true;
        if (signInRequired) ViewData["SignInRequired"] = true;
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await authenticationApiClient.LoginAsync(model.Email, model.Password, model.RememberMe);
        if (!result.Succeeded)
        {
            AddErrors(result.Errors);
            return View(model);
        }

        await CreateSessionAsync(result.Response!);
        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [AllowAnonymous]
    [HttpGet("register")]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        return View(new RegisterViewModel());
    }

    [AllowAnonymous]
    [HttpPost("register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await authenticationApiClient.RegisterAsync(
            model.Email, model.Password, model.FirstName, model.LastName);
        if (!result.Succeeded)
        {
            AddErrors(result.Errors);
            return View(model);
        }

        await CreateSessionAsync(result.Response!);
        return RedirectToAction("Index", "Dashboard");
    }

    [Authorize]
    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var refreshToken = await HttpContext.GetTokenAsync("refresh_token");
        if (!string.IsNullOrWhiteSpace(refreshToken)) await authenticationApiClient.RevokeAsync(refreshToken);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private async Task CreateSessionAsync(
        AuthenticationApiResponse response)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, response.UserId),
            new(ClaimTypes.Name,
                string.IsNullOrWhiteSpace(response.DisplayName) ? response.Email : response.DisplayName),
            new(ClaimTypes.Email, response.Email)
        };
        claims.AddRange(response.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        claims.AddRange(response.Permissions.Select(permission => new Claim(CampusConnect.Framework.Constants.ApplicationPermissions.ClaimType, permission)));

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);
        var accessExpiresAt = DateTime.SpecifyKind(response.ExpiresAtUtc, DateTimeKind.Utc);
        var sessionExpiresAt = DateTime.SpecifyKind(response.RefreshTokenExpiresAtUtc, DateTimeKind.Utc);
        var properties = new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = new DateTimeOffset(sessionExpiresAt),
            IssuedUtc = DateTimeOffset.UtcNow
        };
        properties.StoreTokens(
        [
            new AuthenticationToken
            {
                Name = "access_token",
                Value = response.AccessToken
            },
            new AuthenticationToken
            {
                Name = "access_token_expires_at",
                Value = new DateTimeOffset(accessExpiresAt).ToString("O")
            },
            new AuthenticationToken
            {
                Name = "refresh_token",
                Value = response.RefreshToken
            }
        ]);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            properties);
    }

    private void AddErrors(IEnumerable<string> errors)
    {
        foreach (var error in errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }
}
