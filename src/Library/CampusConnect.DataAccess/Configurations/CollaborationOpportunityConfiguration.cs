using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class CollaborationOpportunityConfiguration : IEntityTypeConfiguration<CollaborationOpportunity>
{
    public void Configure(EntityTypeBuilder<CollaborationOpportunity> builder)
    {
        builder.ToTable("CollaborationOpportunities");
        builder.HasKey(item => item.CollaborationOpportunityId);
        builder.Property(item => item.CreatorUserId).IsRequired().HasMaxLength(450);
        builder.Property(item => item.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.Title).IsRequired().HasMaxLength(120);
        builder.Property(item => item.Topic).IsRequired().HasMaxLength(120);
        builder.Property(item => item.Description).IsRequired().HasMaxLength(3000);
        builder.Property(item => item.RequiredSkills).HasMaxLength(500);
        builder.Property(item => item.Schedule).HasMaxLength(300);
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(item => new { item.Status, item.Kind, item.CreatedAt });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.CreatorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
