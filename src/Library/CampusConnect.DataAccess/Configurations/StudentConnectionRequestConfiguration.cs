using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class StudentConnectionRequestConfiguration : IEntityTypeConfiguration<StudentConnectionRequest>
{
    public void Configure(EntityTypeBuilder<StudentConnectionRequest> builder)
    {
        builder.ToTable("StudentConnectionRequests", table =>
            table.HasCheckConstraint("CK_StudentConnectionRequests_DifferentUsers", "[RequesterUserId] <> [RecipientUserId]"));
        builder.HasKey(x => x.StudentConnectionRequestId);
        builder.Property(x => x.RequesterUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.RecipientUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.RequesterUserId, x.RecipientUserId }).IsUnique();
        builder.HasIndex(x => new { x.RecipientUserId, x.Status, x.CreatedAt });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RequesterUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
