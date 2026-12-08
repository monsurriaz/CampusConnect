using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class DirectMessageConfiguration : IEntityTypeConfiguration<DirectMessage>
{
    public void Configure(EntityTypeBuilder<DirectMessage> builder)
    {
        builder.ToTable("DirectMessages");
        builder.HasKey(x => x.DirectMessageId);
        builder.Property(x => x.SenderUserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.Body).IsRequired().HasMaxLength(4000);
        builder.HasIndex(x => new { x.DirectConversationId, x.SentAt });
        builder.HasIndex(x => new { x.SenderUserId, x.ReadAt });
        builder.HasOne(x => x.Conversation).WithMany(x => x.Messages).HasForeignKey(x => x.DirectConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
