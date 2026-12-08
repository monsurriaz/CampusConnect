using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class CollaborationMessageConfiguration : IEntityTypeConfiguration<CollaborationMessage>
{
    public void Configure(EntityTypeBuilder<CollaborationMessage> builder)
    {
        builder.ToTable("CollaborationMessages");
        builder.HasKey(x => x.CollaborationMessageId);
        builder.Property(x => x.AuthorUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.Body).HasMaxLength(2000).IsRequired();
        builder.HasIndex(x => new { x.CollaborationOpportunityId, x.CreatedAt });
        builder.HasOne<CollaborationOpportunity>().WithMany().HasForeignKey(x => x.CollaborationOpportunityId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
