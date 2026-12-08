using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class CollaborationApplicationConfiguration : IEntityTypeConfiguration<CollaborationApplication>
{
    public void Configure(EntityTypeBuilder<CollaborationApplication> builder)
    {
        builder.ToTable("CollaborationApplications");
        builder.HasKey(item => item.CollaborationApplicationId);
        builder.Property(item => item.ApplicantUserId).IsRequired().HasMaxLength(450);
        builder.Property(item => item.Message).IsRequired().HasMaxLength(1000);
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.DecisionNote).HasMaxLength(1000);
        builder.HasIndex(item => new { item.CollaborationOpportunityId, item.ApplicantUserId }).IsUnique();
        builder.HasIndex(item => new { item.CollaborationOpportunityId, item.Status });
        builder.HasOne<CollaborationOpportunity>().WithMany().HasForeignKey(item => item.CollaborationOpportunityId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.ApplicantUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
