using CampusConnect.Facade.Authentication;
using CampusConnect.Facade.StudentVerification;
using CampusConnect.Facade.Marketplace;
using Microsoft.Extensions.DependencyInjection;

namespace CampusConnect.Facade;

public static class DependencyInjection
{
    public static IServiceCollection AddFacade(this IServiceCollection services)
    {
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IStudentVerificationService, StudentVerificationService>();
        services.AddScoped<IMarketplaceService, MarketplaceService>();
        return services;
    }
}
