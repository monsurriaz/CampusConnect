using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using CampusConnect.Entities.Authorization;
using CampusConnect.DataAccess.Identity;
using CampusConnect.DataAccess.Context;
using CampusConnect.Entities.Students;
using CampusConnect.Framework.Constants;
using CampusConnect.Framework.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CampusConnect.Facade.Authentication;

public sealed class AuthenticationService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext dbContext,
    JwtOptions jwtOptions) : IAuthenticationService
{
    public async Task<AuthenticationResult> RegisterAsync(
        string email,
        string password,
        string? firstName = null,
        string? lastName = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedEmail = email.Trim();
        var executionStrategy = dbContext.Database.CreateExecutionStrategy();
        var registration = await executionStrategy.ExecuteAsync(
            normalizedEmail,
            async (_, currentEmail, operationCancellationToken) =>
            {
                var user = new ApplicationUser
                {
                    UserName = currentEmail,
                    Email = currentEmail
                };

                await using var transaction = await dbContext.Database.BeginTransactionAsync(operationCancellationToken);
                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    await transaction.RollbackAsync(operationCancellationToken);
                    return (User: (ApplicationUser?)null,
                        Errors: createResult.Errors.Select(error => error.Description).ToArray());
                }

                var roleResult = await userManager.AddToRoleAsync(user, ApplicationRoles.Student);
                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync(operationCancellationToken);
                    return (User: (ApplicationUser?)null,
                        Errors: new[] { "The account was created, but its default role could not be assigned." });
                }

                dbContext.StudentProfiles.Add(new StudentProfile
                {
                    UserId = user.Id,
                    FirstName = firstName?.Trim() ?? string.Empty,
                    LastName = lastName?.Trim() ?? string.Empty
                });
                await dbContext.SaveChangesAsync(operationCancellationToken);
                await transaction.CommitAsync(operationCancellationToken);
                return (User: (ApplicationUser?)user, Errors: Array.Empty<string>());
            },
            verifySucceeded: null,
            cancellationToken: cancellationToken);

        if (registration.User is null)
        {
            return AuthenticationResult.Failure(registration.Errors);
        }

        return await CreateAuthenticationResultAsync(registration.User, rememberMe: false, cancellationToken);
    }

    public async Task<AuthenticationResult> LoginAsync(
        string email,
        string password,
        bool rememberMe = false,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            return AuthenticationResult.Failure(["Invalid email or password."]);
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        if (!signInResult.Succeeded)
        {
            return AuthenticationResult.Failure(["Invalid email or password."]);
        }

        return await CreateAuthenticationResultAsync(user, rememberMe, cancellationToken);
    }

    public async Task<AuthenticationResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return AuthenticationResult.Failure(["Your session has expired. Please sign in again."]);

        var tokenHash = HashRefreshToken(refreshToken);
        var now = DateTime.UtcNow;
        var token = await dbContext.AuthenticationRefreshTokens.SingleOrDefaultAsync(
            item => item.TokenHash == tokenHash && item.RevokedAtUtc == null && item.ExpiresAtUtc > now,
            cancellationToken);
        if (token is null)
            return AuthenticationResult.Failure(["Your session has expired. Please sign in again."]);

        var user = await userManager.FindByIdAsync(token.UserId);
        if (user is null || user.LockoutEnabled && user.LockoutEnd > DateTimeOffset.UtcNow)
        {
            token.RevokedAtUtc = now;
            await dbContext.SaveChangesAsync(cancellationToken);
            return AuthenticationResult.Failure(["Your session has expired. Please sign in again."]);
        }

        token.RevokedAtUtc = now;
        var nextRefreshToken = CreateRefreshToken();
        var nextHash = HashRefreshToken(nextRefreshToken);
        dbContext.AuthenticationRefreshTokens.Add(new AuthenticationRefreshToken
        {
            UserId = user.Id,
            TokenHash = nextHash,
            ExpiresAtUtc = token.ExpiresAtUtc
        });
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            return AuthenticationResult.Failure(["Your session has expired. Please sign in again."]);
        }
        return AuthenticationResult.Success(await CreateAuthenticationResponseAsync(
            user, nextRefreshToken, token.ExpiresAtUtc, cancellationToken));
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;
        var tokenHash = HashRefreshToken(refreshToken);
        var token = await dbContext.AuthenticationRefreshTokens.SingleOrDefaultAsync(
            item => item.TokenHash == tokenHash && item.RevokedAtUtc == null, cancellationToken);
        if (token is null) return;
        token.RevokedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<CurrentUserResponse?> GetCurrentUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByIdAsync(userId);
        if (user?.Email is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        var permissions = await GetPermissionsAsync(user.Id, roles.ToArray(), cancellationToken);
        return new CurrentUserResponse(user.Id, user.Email, roles.ToArray(), permissions);
    }

    private async Task<AuthenticationResult> CreateAuthenticationResultAsync(
        ApplicationUser user, bool rememberMe, CancellationToken cancellationToken)
    {
        var refreshToken = CreateRefreshToken();
        var refreshExpiresAt = DateTime.UtcNow.Add(rememberMe ? TimeSpan.FromDays(30) : TimeSpan.FromHours(24));
        dbContext.AuthenticationRefreshTokens.Add(new AuthenticationRefreshToken
        {
            UserId = user.Id,
            TokenHash = HashRefreshToken(refreshToken),
            ExpiresAtUtc = refreshExpiresAt
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return AuthenticationResult.Success(await CreateAuthenticationResponseAsync(
            user, refreshToken, refreshExpiresAt, cancellationToken));
    }

    private async Task<AuthenticationResponse> CreateAuthenticationResponseAsync(
        ApplicationUser user, string refreshToken, DateTime refreshExpiresAt, CancellationToken cancellationToken)
    {
        var roles = await userManager.GetRolesAsync(user);
        var permissions = await GetPermissionsAsync(user.Id, roles.ToArray(), cancellationToken);
        var profile = await dbContext.StudentProfiles.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UserId == user.Id, cancellationToken);
        var displayName = profile is null
            ? string.Empty
            : string.Join(" ", new[] { profile.FirstName, profile.LastName }
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim()));
        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = user.Email ?? user.UserName ?? user.Id;
        }

        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(jwtOptions.AccessTokenLifetimeMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, displayName),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        claims.AddRange(permissions.Select(permission => new Claim(ApplicationPermissions.ClaimType, permission)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: jwtOptions.Issuer,
            audience: jwtOptions.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        return new AuthenticationResponse(
            accessToken,
            expiresAt,
            refreshToken,
            refreshExpiresAt,
            user.Id,
            user.Email ?? string.Empty,
            displayName,
            roles.ToArray(),
            permissions);
    }

    private async Task<string[]> GetPermissionsAsync(string userId, IReadOnlyCollection<string> roles, CancellationToken ct)
    {
        var roleIds = await (from userRole in dbContext.UserRoles
            join role in dbContext.Roles on userRole.RoleId equals role.Id
            where userRole.UserId == userId && roles.Contains(role.Name!)
            select role.Id).ToArrayAsync(ct);
        var inherited = dbContext.RolePermissions.Where(x => roleIds.Contains(x.RoleId) && x.Permission.IsActive)
            .Select(x => x.Permission.Name);
        var direct = dbContext.UserPermissions.Where(x => x.UserId == userId && x.Permission.IsActive)
            .Select(x => x.Permission.Name);
        return await inherited.Union(direct).Distinct().ToArrayAsync(ct);
    }

    private static string CreateRefreshToken() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(64));

    private static string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
