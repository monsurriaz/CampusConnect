using CampusConnect.DataAccess.Identity;
using CampusConnect.Entities.Students;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusConnect.DataAccess.Configurations;

public sealed class CommunityPostReplyConfiguration : IEntityTypeConfiguration<CommunityPostReply>
{
    public void Configure(EntityTypeBuilder<CommunityPostReply> builder)
    {
        builder.ToTable("CommunityPostReplies");
        builder.HasKey(x => x.CommunityPostReplyId);
        builder.Property(x => x.AuthorUserId).IsRequired().HasMaxLength(450);
        builder.Property(x => x.Body).IsRequired().HasMaxLength(2000);
        builder.HasIndex(x => new { x.CommunityPostId, x.CreatedAt });
        builder.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.CommunityPostId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
