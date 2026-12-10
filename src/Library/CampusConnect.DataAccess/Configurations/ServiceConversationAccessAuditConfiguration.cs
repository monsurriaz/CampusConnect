using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class ServiceConversationAccessAuditConfiguration : IEntityTypeConfiguration<ServiceConversationAccessAudit>
{
    public void Configure(EntityTypeBuilder<ServiceConversationAccessAudit> builder)
    {
        builder.ToTable("ServiceConversationAccessAudits");
        builder.HasKey(x => x.ServiceConversationAccessAuditId);
        builder.Property(x => x.StaffUserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(500);
        builder.Property(x => x.ViewedAtUtc).IsRequired();
        builder.HasIndex(x => x.ViewedAtUtc);
        builder.HasIndex(x => new { x.StaffUserId, x.ViewedAtUtc });
        builder.HasIndex(x => x.DirectConversationId);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.StaffUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DirectConversation>().WithMany().HasForeignKey(x => x.DirectConversationId).OnDelete(DeleteBehavior.Restrict);
    }
}
