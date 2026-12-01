using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CampusConnect.Entities.Enums;

namespace CampusConnect.DataAccess.Configurations;

public class StudentVerificationConfiguration
    : IEntityTypeConfiguration<StudentVerification>
{
    public void Configure(EntityTypeBuilder<StudentVerification> builder)
    {
        builder.ToTable("StudentVerifications");

        builder.HasKey(x => x.StudentVerificationId);

        builder.Property(x => x.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(x => x.StudentIdNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.UniversityEmail)
            .HasMaxLength(256);

        builder.Property(x => x.EvidenceFileUrl)
            .HasMaxLength(2048);

        builder.Property(x => x.ReviewNotes)
            .HasMaxLength(1000);

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .HasDefaultValue(StudentVerificationStatus.Pending)
            .HasSentinel((StudentVerificationStatus)0);

        builder.Property(x => x.SubmittedAt)
            .IsRequired();

        builder.HasIndex(x => x.UserId);

        builder.HasIndex(x => new { x.UserId, x.Status });

        // Student who submitted the verification
        builder.HasOne<ApplicationUser>()
            .WithMany(x => x.StudentVerifications)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Administrator who reviewed the verification
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.ReviewedByUserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}