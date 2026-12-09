using CampusConnect.Facade.Authentication;
using CampusConnect.Facade.StudentVerification;
using CampusConnect.Facade.Marketplace;
using CampusConnect.Facade.Resources;
using CampusConnect.Facade.StudentProfiles;
using CampusConnect.Facade.Tutoring;
using CampusConnect.Facade.Collaborations;
using CampusConnect.Facade.CommunityFeed;
using CampusConnect.Facade.Messaging;
using CampusConnect.Facade.Notifications;
using CampusConnect.Facade.Reviews;
using CampusConnect.Facade.Events;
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
        services.AddScoped<ITutorOfferService, TutorOfferService>();
        services.AddScoped<ICollaborationService, CollaborationService>();
        services.AddScoped<ICollaborationChatService, CollaborationChatService>();
        services.AddScoped<ICampusEventService, CampusEventService>();
        services.AddScoped<ICommunityReportService, CommunityReportService>();
        services.AddScoped<ICommunityFeedService, CommunityFeedService>();
        services.AddScoped<CampusConnect.Facade.StudentConnections.IStudentConnectionService, CampusConnect.Facade.StudentConnections.StudentConnectionService>();
        services.AddScoped<IMessagingService, MessagingService>();
        services.AddScoped<IUserNotificationService, UserNotificationService>();
        services.AddScoped<IAdminNotificationService, AdminNotificationService>();
        services.AddScoped<IStudentReviewService, StudentReviewService>();
        services.AddScoped<IMarketplacePurchaseService, MarketplacePurchaseService>();
        return services;
    }
}
