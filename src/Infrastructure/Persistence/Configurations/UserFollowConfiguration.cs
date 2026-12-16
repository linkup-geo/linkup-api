using Domain.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class UserFollowConfiguration : IEntityTypeConfiguration<UserFollow>
{
    public void Configure(EntityTypeBuilder<UserFollow> builder)
    {
            builder.HasKey(f => new { f.FollowerId, f.FolloweeId });

            builder.HasOne<ApplicationUser>()
                .WithMany(u => u.Followings)
                .HasForeignKey(f => f.FollowerId);

            builder.HasOne<ApplicationUser>()
                .WithMany(u => u.Followers)
                .HasForeignKey(f => f.FolloweeId);
    }
}
