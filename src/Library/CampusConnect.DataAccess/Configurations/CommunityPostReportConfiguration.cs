using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class CommunityPostReportConfiguration : IEntityTypeConfiguration<CommunityPostReport>
{
    public void Configure(EntityTypeBuilder<CommunityPostReport> builder)
    {
        builder.ToTable("CommunityPostReports");
        builder.HasKey(x => x.CommunityPostReportId);
        builder.Property(x => x.ReporterUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.ReviewerUserId).HasMaxLength(450);
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(24).IsRequired();
        builder.Property(x => x.ReviewNote).HasMaxLength(1000);
        builder.Property(x => x.AppealNote).HasMaxLength(1000);
        builder.HasIndex(x => new { x.CommunityPostId, x.ReporterUserId }).IsUnique();
        builder.HasIndex(x => new { x.Status, x.CreatedAt });
        builder.HasOne<CommunityPost>().WithMany().HasForeignKey(x => x.CommunityPostId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReporterUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewerUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
