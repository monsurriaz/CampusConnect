using CampusConnect.Entities.Enums;
using CampusConnect.Web.UI.Models.Marketplace;
using CampusConnect.Web.UI.Models.Resources;
using CampusConnect.Web.UI.Models.StudentProfiles;
using CampusConnect.Web.UI.Services;
using CampusConnect.Web.UI.Models.Tutoring;
using CampusConnect.Web.UI.Models.Collaborations;

namespace CampusConnect.Web.UI.Models.Dashboard;

public sealed class AdministratorDashboardViewModel
{
    public IReadOnlyList<PendingStudentVerificationApiItem> PendingVerifications { get; init; } = [];
    public IReadOnlyList<MarketplaceApiListing> PendingListings { get; init; } = [];
    public IReadOnlyList<StudentProfileApiItem> PendingTutors { get; init; } = [];
    public IReadOnlyList<string> Errors { get; init; } = [];
}

public sealed class StudentDashboardViewModel
{
    public IReadOnlyList<MarketplaceApiListing> Listings { get; init; } = [];
    public IReadOnlyList<MarketplaceApiListing> ResourceOffers { get; init; } = [];
    public IReadOnlyList<ResourceRequestApiItem> Requests { get; init; } = [];
    public IReadOnlyList<ResourceRequestApiItem> Inbox { get; init; } = [];
    public IReadOnlyList<TutorSessionApiItem> TutorSessions { get; init; } = [];
    public IReadOnlyList<TutorSessionApiItem> TutorInbox { get; init; } = [];
    public IReadOnlyList<CollaborationApiItem> Collaborations { get; init; } = [];
    public int PendingCollaborationApplications { get; init; }
    public IReadOnlyList<MarketplacePurchaseApiItem> Purchases { get; init; } = [];
    public IReadOnlyList<MarketplacePurchaseApiItem> PurchaseInbox { get; init; } = [];
    public StudentVerificationStatus? VerificationStatus { get; init; }
    public bool HasVerificationRequest { get; init; }
    public bool HasProfile { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];
}
