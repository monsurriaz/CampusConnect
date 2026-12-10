using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Authorization;
using CampusConnect.Entities.Common;
using CampusConnect.Entities.Marketplace;
using CampusConnect.Entities.Resources;
using CampusConnect.Entities.Students;
using CampusConnect.Entities.Events;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.DataAccess.Context;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Student entities
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();

    public DbSet<TutorOffer> TutorOffers => Set<TutorOffer>();

    public DbSet<CommunityPost> CommunityPosts => Set<CommunityPost>();

    public DbSet<CommunityPostReply> CommunityPostReplies => Set<CommunityPostReply>();
    public DbSet<CommunityPostReport> CommunityPostReports => Set<CommunityPostReport>();
    public DbSet<CampusEvent> CampusEvents => Set<CampusEvent>();
    public DbSet<CampusEventRegistration> CampusEventRegistrations => Set<CampusEventRegistration>();

    public DbSet<DirectConversation> DirectConversations => Set<DirectConversation>();

    public DbSet<DirectMessage> DirectMessages => Set<DirectMessage>();

    public DbSet<ServiceConversationAccessAudit> ServiceConversationAccessAudits => Set<ServiceConversationAccessAudit>();

    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();

    public DbSet<StudentReview> StudentReviews => Set<StudentReview>();

    public DbSet<StudentConnectionRequest> StudentConnectionRequests => Set<StudentConnectionRequest>();

    public DbSet<StudentVerification> StudentVerifications =>
        Set<StudentVerification>();

    public DbSet<MarketplaceListing> MarketplaceListings =>
        Set<MarketplaceListing>();

    public DbSet<MarketplacePurchase> MarketplacePurchases => Set<MarketplacePurchase>();

    public DbSet<ResourceRequest> ResourceRequests => Set<ResourceRequest>();

    public DbSet<TutorSessionRequest> TutorSessionRequests => Set<TutorSessionRequest>();

    public DbSet<CollaborationOpportunity> CollaborationOpportunities => Set<CollaborationOpportunity>();

    public DbSet<CollaborationApplication> CollaborationApplications => Set<CollaborationApplication>();

    public DbSet<CollaborationMessage> CollaborationMessages => Set<CollaborationMessage>();

    // Authorization entities
    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();

    public DbSet<AuthenticationRefreshToken> AuthenticationRefreshTokens => Set<AuthenticationRefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly
        );
    }

    // Automatically manage audit timestamps
    private void ApplyAuditTimestamps()
    {
        var currentTime = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = currentTime;
                    entry.Entity.UpdatedAt = null;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = currentTime;

                    // CreatedAt should never change after insertion.
                    entry.Property(x => x.CreatedAt).IsModified = false;
                    break;
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditTimestamps();

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditTimestamps();

        return base.SaveChangesAsync(
            acceptAllChangesOnSuccess,
            cancellationToken
        );
    }
}
