using CampusConnect.Facade.Authentication;
using CampusConnect.Facade.StudentVerification;
using CampusConnect.Facade.Marketplace;
using CampusConnect.Facade.Resources;
using CampusConnect.Facade.StudentProfiles;
using CampusConnect.Facade.Tutoring;
using CampusConnect.Facade.Collaborations;
using Microsoft.Extensions.DependencyInjection;

namespace CampusConnect.Facade;

public static class DependencyInjection
{
    public static IServiceCollection AddFacade(this IServiceCollection services)
    {
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IStudentVerificationService, StudentVerificationService>();
        services.AddScoped<IMarketplaceService, MarketplaceService>();
        services.AddScoped<IResourceRequestService, ResourceRequestService>();
        services.AddScoped<IStudentProfileService, StudentProfileService>();
        services.AddScoped<ITutorSessionService, TutorSessionService>();
        services.AddScoped<ICollaborationService, CollaborationService>();
        services.AddScoped<IMarketplacePurchaseService, MarketplacePurchaseService>();
        return services;
    }
}
