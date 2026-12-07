using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class TutorSessionRequestConfiguration : IEntityTypeConfiguration<TutorSessionRequest>
{
    public void Configure(EntityTypeBuilder<TutorSessionRequest> builder)
    {
        builder.ToTable("TutorSessionRequests");
        builder.HasKey(item => item.TutorSessionRequestId);
        builder.Property(item => item.TutorUserId).IsRequired().HasMaxLength(450);
        builder.Property(item => item.StudentUserId).IsRequired().HasMaxLength(450);
        builder.Property(item => item.Subject).IsRequired().HasMaxLength(120);
        builder.Property(item => item.Message).HasMaxLength(1000);
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.DecisionNote).HasMaxLength(1000);
        builder.HasIndex(item => new { item.TutorUserId, item.Status, item.RequestedFor });
        builder.HasIndex(item => new { item.StudentUserId, item.CreatedAt });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.TutorUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(item => item.StudentUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TutorOffer>().WithMany().HasForeignKey(item => item.TutorOfferId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
