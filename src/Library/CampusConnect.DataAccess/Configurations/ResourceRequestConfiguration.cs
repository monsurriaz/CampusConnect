using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Resources;
using CampusConnect.Entities.Marketplace;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class ResourceRequestConfiguration : IEntityTypeConfiguration<ResourceRequest>
{
    public void Configure(EntityTypeBuilder<ResourceRequest> builder)
    {
        builder.ToTable("ResourceRequests");
        builder.HasKey(request => request.ResourceRequestId);
        builder.Property(request => request.RequesterUserId).IsRequired().HasMaxLength(450);
        builder.Property(request => request.Kind).HasConversion<string>().HasMaxLength(20);
        builder.Property(request => request.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(request => request.PaymentMethod).HasConversion<string>().HasMaxLength(30);
        builder.Property(request => request.PaymentTransactionId).HasMaxLength(100);
        builder.Property(request => request.Message).HasMaxLength(500);
        builder.Property(request => request.DecisionNote).HasMaxLength(1000);
        builder.Property(request => request.DailyRateAtRequest).HasPrecision(12, 2);
        builder.Property(request => request.TotalAmount).HasPrecision(12, 2);
        builder.HasIndex(request => new { request.MarketplaceListingId, request.Status });
        builder.HasIndex(request => new { request.RequesterUserId, request.CreatedAt });
        builder.HasOne<MarketplaceListing>()
            .WithMany()
            .HasForeignKey(request => request.MarketplaceListingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(request => request.RequesterUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
