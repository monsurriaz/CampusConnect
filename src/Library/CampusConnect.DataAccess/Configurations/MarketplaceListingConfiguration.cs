using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Marketplace;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class MarketplaceListingConfiguration : IEntityTypeConfiguration<MarketplaceListing>
{
    public void Configure(EntityTypeBuilder<MarketplaceListing> builder)
    {
        builder.ToTable("MarketplaceListings");
        builder.HasKey(item => item.MarketplaceListingId);
        builder.Property(item => item.SellerUserId).IsRequired().HasMaxLength(450);
        builder.Property(item => item.Title).IsRequired().HasMaxLength(120);
        builder.Property(item => item.Description).IsRequired().HasMaxLength(3000);
        builder.Property(item => item.Kind).HasConversion<string>().HasMaxLength(20).HasDefaultValue(MarketplaceListingKind.Product);
        builder.Property(item => item.ServiceCategory).HasConversion<string>().HasMaxLength(50);
        builder.Property(item => item.Category).HasConversion<string>().HasMaxLength(40);
        builder.Property(item => item.Condition).HasConversion<string>().HasMaxLength(30);
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(item => item.Mode).HasConversion<string>().HasMaxLength(30)
            .HasDefaultValue(MarketplaceListingMode.Sale);
        builder.Property(item => item.Price).HasPrecision(12, 2);
        builder.Property(item => item.DailyRentalRate).HasPrecision(12, 2);
        builder.Property(item => item.TrackInventory).HasDefaultValue(false);
        builder.ToTable("MarketplaceListings", table => table.HasCheckConstraint("CK_MarketplaceListings_InventoryQuantity", "[InventoryQuantity] IS NULL OR [InventoryQuantity] >= 0"));
        builder.Property(item => item.ImageUrl).HasMaxLength(2048);
        builder.Property(item => item.ReviewNotes).HasMaxLength(1000);
        builder.Property(item => item.ReviewerUserId).HasMaxLength(450);
        builder.HasIndex(item => new { item.Status, item.Category, item.CreatedAt });
        builder.HasIndex(item => item.SellerUserId);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(item => item.SellerUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(item => item.ReviewerUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
