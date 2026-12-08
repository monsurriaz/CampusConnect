using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Marketplace;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class StudentReviewConfiguration : IEntityTypeConfiguration<StudentReview>
{
    public void Configure(EntityTypeBuilder<StudentReview> builder)
    {
        builder.ToTable("StudentReviews", table =>
        {
            table.HasCheckConstraint("CK_StudentReviews_OneContext",
                "([MarketplacePurchaseId] IS NOT NULL AND [TutorSessionRequestId] IS NULL) OR ([MarketplacePurchaseId] IS NULL AND [TutorSessionRequestId] IS NOT NULL)");
            table.HasCheckConstraint("CK_StudentReviews_Rating", "[Rating] >= 1 AND [Rating] <= 5");
        });
        builder.HasKey(x => x.StudentReviewId);
        builder.Property(x => x.ReviewerUserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.ReviewedUserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.Comment).HasMaxLength(2000);
        builder.HasIndex(x => x.ReviewedUserId);
        builder.HasIndex(x => new { x.ReviewerUserId, x.CreatedAt });
        builder.HasIndex(x => x.MarketplacePurchaseId).IsUnique().HasFilter("[MarketplacePurchaseId] IS NOT NULL");
        builder.HasIndex(x => x.TutorSessionRequestId).IsUnique().HasFilter("[TutorSessionRequestId] IS NOT NULL");
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewerUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MarketplacePurchase>().WithMany().HasForeignKey(x => x.MarketplacePurchaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TutorSessionRequest>().WithMany().HasForeignKey(x => x.TutorSessionRequestId).OnDelete(DeleteBehavior.Restrict);
    }
}
