using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class DirectConversationConfiguration : IEntityTypeConfiguration<DirectConversation>
{
    public void Configure(EntityTypeBuilder<DirectConversation> builder)
    {
        builder.ToTable("DirectConversations");
        builder.HasKey(x => x.DirectConversationId);
        builder.Property(x => x.ParticipantOneUserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.ParticipantTwoUserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.ContextType).HasMaxLength(40);
        builder.Property(x => x.ContextLabel).HasMaxLength(160);
        builder.HasIndex(x => new { x.ParticipantOneUserId, x.ParticipantTwoUserId })
            .IsUnique().HasFilter("[ContextType] IS NULL");
        builder.HasIndex(x => new { x.ParticipantOneUserId, x.ParticipantTwoUserId, x.ContextType, x.ContextId })
            .IsUnique().HasFilter("[ContextType] IS NOT NULL");
        builder.HasIndex(x => x.LastMessageAt);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ParticipantOneUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ParticipantTwoUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
