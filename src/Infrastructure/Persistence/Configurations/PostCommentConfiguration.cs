using Domain.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class PostCommentConfiguration : IEntityTypeConfiguration<PostComment>
{
    public void Configure(EntityTypeBuilder<PostComment> builder)
    {
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(pc => pc.AuthorId);

            // The comments of a post, newest first.
            builder.HasIndex(pc => new { pc.PostId, pc.CreatedAt });
    }
}
