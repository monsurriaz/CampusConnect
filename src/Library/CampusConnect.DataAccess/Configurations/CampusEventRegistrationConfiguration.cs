using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class CampusEventRegistrationConfiguration : IEntityTypeConfiguration<CampusEventRegistration>
{
    public void Configure(EntityTypeBuilder<CampusEventRegistration> builder)
    {
        builder.ToTable("CampusEventRegistrations");
        builder.HasKey(x => x.CampusEventRegistrationId);
        builder.Property(x => x.StudentUserId).HasMaxLength(450).IsRequired();
        builder.HasIndex(x => new { x.CampusEventId, x.StudentUserId }).IsUnique();
        builder.HasOne(x => x.CampusEvent).WithMany(x => x.Registrations)
            .HasForeignKey(x => x.CampusEventId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StudentUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
