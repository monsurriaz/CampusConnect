using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public class UserPermissionConfiguration
    : IEntityTypeConfiguration<UserPermission>
{
    public void Configure(EntityTypeBuilder<UserPermission> builder)
    {
        builder.ToTable("UserPermissions");

        builder.HasKey(x => new { x.UserId, x.PermissionId });

        builder.Property(x => x.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(x => x.GrantedByUserId)
            .HasMaxLength(450);

        builder.Property(x => x.GrantedAt)
            .IsRequired();

        // User receiving the permission
        builder.HasOne<ApplicationUser>()
            .WithMany(x => x.UserPermissions)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Administrator or user granting the permission
        builder.HasOne<ApplicationUser>()
            .WithMany(x => x.GrantedPermissions)
            .HasForeignKey(x => x.GrantedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Permission)
            .WithMany(x => x.UserPermissions)
            .HasForeignKey(x => x.PermissionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}