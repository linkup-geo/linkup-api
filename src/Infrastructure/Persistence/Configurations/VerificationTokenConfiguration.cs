using Domain.Entities;
using Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

internal sealed class VerificationTokenConfiguration : IEntityTypeConfiguration<VerificationToken>
{
    public void Configure(EntityTypeBuilder<VerificationToken> builder)
    {
            builder.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(vt => vt.UserId);

            builder
                .HasIndex(vt => vt.Token)
                .IsUnique();

            // The latest token of one kind, for the resend cooldown.
            builder.HasIndex(vt => new { vt.UserId, vt.Type, vt.CreatedAt });
    }
}
