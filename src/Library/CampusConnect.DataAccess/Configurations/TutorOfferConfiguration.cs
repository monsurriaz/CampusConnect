using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class TutorOfferConfiguration : IEntityTypeConfiguration<TutorOffer>
{
    public void Configure(EntityTypeBuilder<TutorOffer> builder)
    {
        builder.ToTable("TutorOffers");
        builder.HasKey(x => x.TutorOfferId);
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.Subject).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Introduction).IsRequired().HasMaxLength(1000);
        builder.Property(x => x.HourlyRate).HasPrecision(10, 2);
        builder.Property(x => x.Availability).HasMaxLength(300);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ReviewNotes).HasMaxLength(1000);
        builder.Property(x => x.ReviewerUserId).HasMaxLength(450);
        builder.HasIndex(x => new { x.Status, x.IsActive, x.Subject });
        builder.HasIndex(x => x.UserId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewerUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
