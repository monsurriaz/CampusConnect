using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Students;
using CampusConnect.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public class StudentProfileConfiguration
    : IEntityTypeConfiguration<StudentProfile>
{
    public void Configure(EntityTypeBuilder<StudentProfile> builder)
    {
        builder.ToTable("StudentProfiles");

        builder.HasKey(x => x.StudentProfileId);

        builder.Property(x => x.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(x => x.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.NormalizedUsername).HasMaxLength(30);

        builder.Property(x => x.Department)
            .HasMaxLength(150);

        builder.Property(x => x.Program)
            .HasMaxLength(150);

        builder.Property(x => x.AcademicBatch)
            .HasMaxLength(50);

        builder.Property(x => x.Bio)
            .HasMaxLength(1000);

        builder.Property(x => x.ProfileImageUrl)
            .HasMaxLength(2048);

        builder.Property(x => x.OffersTutoring)
            .HasDefaultValue(false);

        builder.Property(x => x.TutoringSubjects)
            .HasMaxLength(300);

        builder.Property(x => x.TutoringIntroduction)
            .HasMaxLength(1000);

        builder.Property(x => x.TutoringHourlyRate)
            .HasPrecision(10, 2);

        builder.Property(x => x.TutoringAvailability)
            .HasMaxLength(300);

        builder.Property(x => x.TutorOfferStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(TutorOfferStatus.None);

        builder.Property(x => x.TutorReviewNotes)
            .HasMaxLength(1000);

        builder.Property(x => x.TutorReviewerUserId)
            .HasMaxLength(450);

        builder.HasIndex(x => x.UserId)
            .IsUnique();

        builder.HasIndex(x => x.NormalizedUsername)
            .IsUnique()
            .HasFilter("[NormalizedUsername] IS NOT NULL");

        builder.HasOne<ApplicationUser>()
            .WithOne(x => x.StudentProfile)
            .HasForeignKey<StudentProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
