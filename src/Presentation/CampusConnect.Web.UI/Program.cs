using CampusConnect.Web.UI.Middleware;
using Microsoft.AspNetCore.Authentication.Cookies;
using CampusConnect.Web.UI.Services;

var builder = WebApplication.CreateBuilder(args);

var authenticationApiBaseAddress = builder.Configuration["AuthenticationApi:BaseAddress"]
    ?? throw new InvalidOperationException(
        "Configuration value 'AuthenticationApi:BaseAddress' is required.");

builder.Services.AddHttpClient<AuthenticationApiClient>(client =>
{
    client.BaseAddress = new Uri(authenticationApiBaseAddress);
});
builder.Services.AddHttpClient<StudentVerificationApiClient>(client =>
{
    client.BaseAddress = new Uri(authenticationApiBaseAddress);
});
builder.Services.AddScoped<StudentVerificationStatusService>();
builder.Services.AddHttpClient<MarketplaceApiClient>(client =>
{
    client.BaseAddress = new Uri(authenticationApiBaseAddress);
});
builder.Services.AddHttpClient<StudentProfileApiClient>(client =>
{
    client.BaseAddress = new Uri(authenticationApiBaseAddress);
});
builder.Services.AddHttpClient<CollaborationApiClient>(client =>
{
    client.BaseAddress = new Uri(authenticationApiBaseAddress);
});
builder.Services.AddHttpClient<CommunityFeedApiClient>(client =>
{
    client.BaseAddress = new Uri(authenticationApiBaseAddress);
});
builder.Services.AddHttpClient<StudentConnectionsApiClient>(client =>
{
    client.BaseAddress = new Uri(authenticationApiBaseAddress);
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddHttpClient<MessagingApiClient>(client =>
{
    client.BaseAddress = new Uri(authenticationApiBaseAddress);
});
builder.Services.AddHttpClient<NotificationsApiClient>(client =>
{
    client.BaseAddress = new Uri(authenticationApiBaseAddress);
});
builder.Services.AddHttpClient<ReviewsApiClient>(client =>
{
    client.BaseAddress = new Uri(authenticationApiBaseAddress);
});
builder.Services.AddHttpClient<AdministrationApiClient>(client => client.BaseAddress = new Uri(authenticationApiBaseAddress));
builder.Services.AddHttpClient<CampusEventsApiClient>(client => client.BaseAddress = new Uri(authenticationApiBaseAddress));

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "CampusConnect.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/auth/login";
        options.AccessDeniedPath = "/auth/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(24);
        options.SlidingExpiration = false;
        options.Events.OnRedirectToLogin = context =>
        {
            var target = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(context.RedirectUri, "signInRequired", "true");
            context.Response.Redirect(target);
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in new[]
    {
        CampusConnect.Framework.Constants.ApplicationPermissions.StudentVerificationReview,
        CampusConnect.Framework.Constants.ApplicationPermissions.ListingModerate,
        CampusConnect.Framework.Constants.ApplicationPermissions.CampusEventManage,
        CampusConnect.Framework.Constants.ApplicationPermissions.CommunityReportManage,
        CampusConnect.Framework.Constants.ApplicationPermissions.StaffAccessManage,
        CampusConnect.Framework.Constants.ApplicationPermissions.ServiceConversationReadAll
    })
        options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser()
            .RequireClaim(CampusConnect.Framework.Constants.ApplicationPermissions.ClaimType, permission));
});

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
// Marketplace photos are added at runtime, so serve files from wwwroot in addition to build-time assets.
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseMiddleware<SessionRefreshMiddleware>();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
