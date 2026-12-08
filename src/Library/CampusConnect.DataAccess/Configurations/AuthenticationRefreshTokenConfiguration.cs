using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class AuthenticationRefreshTokenConfiguration : IEntityTypeConfiguration<AuthenticationRefreshToken>
{
    public void Configure(EntityTypeBuilder<AuthenticationRefreshToken> builder)
    {
        builder.ToTable("AuthenticationRefreshTokens");
        builder.HasKey(x => x.AuthenticationRefreshTokenId);
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.TokenHash).IsRequired().HasMaxLength(64);
        builder.Property(x => x.RevokedAtUtc).IsConcurrencyToken();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.ExpiresAtUtc, x.RevokedAtUtc });
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
