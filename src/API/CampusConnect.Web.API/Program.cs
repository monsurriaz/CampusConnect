using CampusConnect.DataAccess;
using CampusConnect.DataAccess.Seeding;
using CampusConnect.Facade;
using CampusConnect.Framework.Constants;
using CampusConnect.Framework.Security;
using CampusConnect.Web.API.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusConnect.DataAccess.Identity;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDataAccess(builder.Configuration);
builder.Services.AddFacade();

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("JWT configuration section 'Jwt' is required.");
var signingKey = builder.Configuration[$"{JwtOptions.SectionName}:SigningKey"];
if (string.IsNullOrWhiteSpace(jwtOptions.Issuer)
    || string.IsNullOrWhiteSpace(jwtOptions.Audience)
    || jwtOptions.AccessTokenLifetimeMinutes <= 0
    || string.IsNullOrWhiteSpace(signingKey)
    || Encoding.UTF8.GetByteCount(signingKey) < 32)
{
    throw new InvalidOperationException(
        "Configure Jwt:Issuer, Jwt:Audience, a positive Jwt:AccessTokenLifetimeMinutes, " +
        "and a Jwt:SigningKey of at least 32 UTF-8 bytes. Store the signing key in User Secrets.");
}

var configuredJwtOptions = new JwtOptions
{
    Issuer = jwtOptions.Issuer,
    Audience = jwtOptions.Audience,
    AccessTokenLifetimeMinutes = jwtOptions.AccessTokenLifetimeMinutes,
    SigningKey = signingKey
};
builder.Services.AddSingleton(configuredJwtOptions);

var signingSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
builder.Services
    .AddAuthentication(options =>
    {
        // AddIdentity registers cookie defaults. The API must explicitly use
        // bearer authentication for authentication, challenges, and forbids.
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = configuredJwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = configuredJwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingSecurityKey,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userId = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? context.Principal?.FindFirst("sub")?.Value;
                if (string.IsNullOrWhiteSpace(userId)) { context.Fail("The account could not be validated."); return; }
                var manager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                var user = await manager.FindByIdAsync(userId);
                if (user is null || user.LockoutEnabled && user.LockoutEnd > DateTimeOffset.UtcNow)
                { context.Fail("This account is unavailable."); return; }
                var identity = context.Principal?.Identity as ClaimsIdentity;
                if (identity is null) { context.Fail("The account could not be validated."); return; }
                foreach (var roleClaim in identity.FindAll(ClaimTypes.Role).ToArray()) identity.RemoveClaim(roleClaim);
                var roles = await manager.GetRolesAsync(user);
                foreach (var role in roles) identity.AddClaim(new Claim(ClaimTypes.Role, role));
                foreach (var permissionClaim in identity.FindAll(ApplicationPermissions.ClaimType).ToArray()) identity.RemoveClaim(permissionClaim);
                var db = context.HttpContext.RequestServices.GetRequiredService<CampusConnect.DataAccess.Context.ApplicationDbContext>();
                var roleIds = await (from userRole in db.UserRoles join role in db.Roles on userRole.RoleId equals role.Id
                    where userRole.UserId == userId && roles.Contains(role.Name!) select role.Id).ToArrayAsync();
                var permissionNames = await db.RolePermissions.Where(x => roleIds.Contains(x.RoleId) && x.Permission.IsActive)
                    .Select(x => x.Permission.Name).Union(db.UserPermissions.Where(x => x.UserId == userId && x.Permission.IsActive)
                        .Select(x => x.Permission.Name)).Distinct().ToArrayAsync();
                foreach (var permission in permissionNames) identity.AddClaim(new Claim(ApplicationPermissions.ClaimType, permission));
            }
        };
    });
// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(
        ApplicationPermissions.StudentVerificationSubmit,
        policy => policy.RequireAuthenticatedUser().AddRequirements(
            new PermissionRequirement(ApplicationPermissions.StudentVerificationSubmit)));
    options.AddPolicy(
        ApplicationPermissions.StudentVerificationViewOwn,
        policy => policy.RequireAuthenticatedUser().AddRequirements(
            new PermissionRequirement(ApplicationPermissions.StudentVerificationViewOwn)));
    options.AddPolicy(
        ApplicationPermissions.StudentVerificationReview,
        policy => policy.RequireAuthenticatedUser().AddRequirements(
            new PermissionRequirement(ApplicationPermissions.StudentVerificationReview)));
    options.AddPolicy(
        ApplicationPermissions.ListingCreate,
        policy => policy.RequireAuthenticatedUser().AddRequirements(
            new PermissionRequirement(ApplicationPermissions.ListingCreate)));
    options.AddPolicy(
        ApplicationPermissions.ListingModerate,
        policy => policy.RequireAuthenticatedUser().AddRequirements(
            new PermissionRequirement(ApplicationPermissions.ListingModerate)));
    options.AddPolicy(ApplicationPermissions.CampusEventManage,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.CampusEventManage)));
    options.AddPolicy(ApplicationPermissions.CommunityReportManage,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.CommunityReportManage)));
    options.AddPolicy(ApplicationPermissions.StaffAccessManage,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.StaffAccessManage)));
    options.AddPolicy(ApplicationPermissions.ServiceConversationReadAll,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.ServiceConversationReadAll)));
    options.AddPolicy(ApplicationPermissions.ResourceView,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.ResourceView)));
    options.AddPolicy(ApplicationPermissions.ResourceCreate,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.ResourceCreate)));
    options.AddPolicy(ApplicationPermissions.ResourceRequest,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.ResourceRequest)));
    options.AddPolicy(ApplicationPermissions.ResourceManageRequests,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.ResourceManageRequests)));
    options.AddPolicy(ApplicationPermissions.TutoringRequest,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.TutoringRequest)));
    options.AddPolicy(ApplicationPermissions.TutoringManageRequests,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.TutoringManageRequests)));
    options.AddPolicy(ApplicationPermissions.CollaborationView,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.CollaborationView)));
    options.AddPolicy(ApplicationPermissions.CollaborationCreate,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.CollaborationCreate)));
    options.AddPolicy(ApplicationPermissions.CollaborationApply,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.CollaborationApply)));
    options.AddPolicy(ApplicationPermissions.CollaborationManage,
        policy => policy.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(ApplicationPermissions.CollaborationManage)));
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// The API is the single owner of initial data seeding. The MVC host shares
// the database and should not run a second startup seeder.
await using (var scope = app.Services.CreateAsyncScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<InitialDataSeeder>();
    await seeder.SeedAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
