using Domain.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class PostReactionConfiguration : IEntityTypeConfiguration<PostReaction>
{
    public void Configure(EntityTypeBuilder<PostReaction> builder)
    {
            builder.HasKey(pr => new { pr.PostId, pr.UserId });

            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(pr => pr.UserId);
    }
}
