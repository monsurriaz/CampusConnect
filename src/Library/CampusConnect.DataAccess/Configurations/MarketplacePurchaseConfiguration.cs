using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Enums;
using CampusConnect.Entities.Marketplace;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class MarketplacePurchaseConfiguration : IEntityTypeConfiguration<MarketplacePurchase>
{
    public void Configure(EntityTypeBuilder<MarketplacePurchase> builder)
    {
        builder.ToTable("MarketplacePurchases");
        builder.HasKey(x => x.MarketplacePurchaseId);
        builder.Property(x => x.BuyerUserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.SellerUserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.TransactionId).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Note).HasMaxLength(1000);
        builder.Property(x => x.Quantity).HasDefaultValue(1);
        builder.ToTable("MarketplacePurchases", table => table.HasCheckConstraint("CK_MarketplacePurchases_Quantity", "[Quantity] > 0"));
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.HasIndex(x => new { x.BuyerUserId, x.Status });
        builder.HasIndex(x => new { x.SellerUserId, x.Status });
        builder.HasOne(x => x.Listing).WithMany().HasForeignKey(x => x.MarketplaceListingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.BuyerUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SellerUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
