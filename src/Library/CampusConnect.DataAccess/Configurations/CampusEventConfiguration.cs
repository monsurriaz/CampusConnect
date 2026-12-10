using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class CampusEventConfiguration : IEntityTypeConfiguration<CampusEvent>
{
    public void Configure(EntityTypeBuilder<CampusEvent> builder)
    {
        builder.ToTable("CampusEvents");
        builder.HasKey(x => x.CampusEventId);
        builder.Property(x => x.OrganizerUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.Location).HasMaxLength(200);
        builder.HasIndex(x => new { x.IsPublished, x.StartsAt });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OrganizerUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
