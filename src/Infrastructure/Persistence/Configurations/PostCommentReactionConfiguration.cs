using Domain.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class PostCommentReactionConfiguration : IEntityTypeConfiguration<PostCommentReaction>
{
    public void Configure(EntityTypeBuilder<PostCommentReaction> builder)
    {
            builder.HasKey(r => new { r.PostCommentId, r.UserId });

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(r => r.UserId);
    }
}
