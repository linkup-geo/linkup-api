using Domain.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class PostConfiguration : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> builder)
    {
            builder.HasOne<ApplicationUser>()
                .WithMany(u => u.Posts)
                .HasForeignKey(p => p.AuthorId);

            builder.HasIndex(p => new { p.CreatedAt, p.Id });

            // spatial column (geometry) + index
            // 4326 → SRID (Spatial Reference System Identifier) (global standart for latitude longtitude)
            builder.Property(p => p.Location).HasColumnType("geography (Point,4326)");
            // Generalized Search Tree
            builder.HasIndex(p => p.Location).HasMethod("GIST");
    }
}
