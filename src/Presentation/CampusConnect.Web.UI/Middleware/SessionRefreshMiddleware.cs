using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.WebUtilities;
using CampusConnect.Web.UI.Services;

namespace CampusConnect.Web.UI.Middleware;

public sealed class SessionRefreshMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AuthenticationApiClient authenticationApi)
    {
        if (context.Request.Path.StartsWithSegments("/auth/login")
            || context.Request.Path.StartsWithSegments("/auth/register")
            || context.Request.Path.StartsWithSegments("/auth/logout"))
        {
            await next(context);
            return;
        }

        var ticket = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = ticket.Principal;
        if (!ticket.Succeeded || principal?.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var properties = ticket.Properties;
        var refreshToken = properties.GetTokenValue("refresh_token");
        var expiryText = properties.GetTokenValue("access_token_expires_at");
        if (DateTimeOffset.TryParse(expiryText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var accessExpiry)
            && accessExpiry > DateTimeOffset.UtcNow.AddMinutes(1))
        {
            var accessToken = properties.GetTokenValue("access_token");
            if (!string.IsNullOrWhiteSpace(accessToken)
                && principal.Identity is ClaimsIdentity identity)
            {
                var current = await authenticationApi.CurrentUserAsync(accessToken, context.RequestAborted);
                if (current.Succeeded && UpdateAuthorizationClaims(identity, current.Value!.Roles, current.Value.Permissions))
                {
                    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
                    context.User = principal;
                }
            }
            await next(context);
            return;
        }

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            await ExpireSessionAsync(context);
            return;
        }

        var refreshed = await authenticationApi.RefreshAsync(refreshToken);
        if (!refreshed.Succeeded)
        {
            if (refreshed.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
            {
                await ExpireSessionAsync(context);
                return;
            }

            // A temporary API outage is not proof that the user's session has expired.
            await next(context);
            return;
        }

        var response = refreshed.Response!;
        if (principal.Identity is ClaimsIdentity refreshedIdentity)
        {
            UpdateAuthorizationClaims(refreshedIdentity, response.Roles, response.Permissions);
        }
        var tokens = properties.GetTokens()
            .Where(token => token.Name is not "access_token" and not "access_token_expires_at" and not "refresh_token")
            .ToList();
        tokens.Add(new AuthenticationToken { Name = "access_token", Value = response.AccessToken });
        tokens.Add(new AuthenticationToken { Name = "access_token_expires_at", Value = response.ExpiresAtUtc.ToUniversalTime().ToString("O") });
        tokens.Add(new AuthenticationToken { Name = "refresh_token", Value = response.RefreshToken });
        properties.StoreTokens(tokens);
        properties.ExpiresUtc = new DateTimeOffset(DateTime.SpecifyKind(response.RefreshTokenExpiresAtUtc, DateTimeKind.Utc));
        await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
        context.User = principal;
        await next(context);
    }

    private static bool UpdateAuthorizationClaims(ClaimsIdentity identity, IReadOnlyList<string> roles, IReadOnlyList<string> permissions)
    {
        var roleType = ClaimTypes.Role;
        var permissionType = CampusConnect.Framework.Constants.ApplicationPermissions.ClaimType;
        var currentRoles = identity.FindAll(roleType).Select(x => x.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var newRoles = roles.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var currentPermissions = identity.FindAll(permissionType).Select(x => x.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var newPermissions = permissions.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        if (currentRoles.SequenceEqual(newRoles, StringComparer.Ordinal)
            && currentPermissions.SequenceEqual(newPermissions, StringComparer.Ordinal)) return false;
        foreach (var claim in identity.FindAll(roleType).Concat(identity.FindAll(permissionType)).ToArray()) identity.RemoveClaim(claim);
        foreach (var role in newRoles) identity.AddClaim(new Claim(roleType, role));
        foreach (var permission in newPermissions) identity.AddClaim(new Claim(permissionType, permission));
        return true;
    }

    private static async Task ExpireSessionAsync(HttpContext context)
    {
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        context.User = new ClaimsPrincipal(new ClaimsIdentity());
        var returnUrl = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
        var loginUrl = QueryHelpers.AddQueryString("/auth/login", new Dictionary<string, string?>
        {
            ["sessionExpired"] = "true",
            ["returnUrl"] = returnUrl
        });
        context.Response.Redirect(loginUrl);
    }
}
