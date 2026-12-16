using Application.Common.Interfaces;
using Application.Common.Models;
using Domain.Entities;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IApplicationDbContext
{
    public DbSet<Post> Posts { get; set; } = null!;
    public DbSet<PostPhoto> PostPhotos { get; set; } = null!;
    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
    public DbSet<PostReaction> PostReactions { get; set; } = null!;
    public DbSet<PostCommentReaction> PostCommentReactions { get; set; } = null!;
    public DbSet<UserFollow> UserFollows { get; set; } = null!;
    public DbSet<VerificationToken> VerificationTokens { get; set; } = null!;
    public DbSet<PostComment> PostComments { get; set; } = null!;

    public IQueryable<UserView> UserViews =>
        Users.Select(u => new UserView
        {
            Id = u.Id,
            DisplayName = u.DisplayName,
            Email = u.Email!,
            EmailConfirmed = u.EmailConfirmed
        });

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Post>(entity =>
        {
            entity.HasOne<ApplicationUser>()
                .WithMany(u => u.Posts)
                .HasForeignKey(p => p.AuthorId);

            entity.HasIndex(p => new { p.CreatedAt, p.Id });

            // spatial column (geometry) + index
            // 4326 → SRID (Spatial Reference System Identifier) (global standart for latitude longtitude)
            entity.Property(p => p.Location).HasColumnType("geography (Point,4326)");
            // Generalized Search Tree
            entity.HasIndex(p => p.Location).HasMethod("GIST");
        });

        builder.Entity<PostReaction>(entity =>
        {
            entity.HasKey(pr => new { pr.PostId, pr.UserId });

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(pr => pr.UserId);
        });

        builder.Entity<PostCommentReaction>(entity =>
        {
            entity.HasKey(r => new { r.PostCommentId, r.UserId });

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(r => r.UserId);
        });

        builder.Entity<PostComment>(entity =>
        {
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(pc => pc.AuthorId);

            // The comments of a post, newest first.
            entity.HasIndex(pc => new { pc.PostId, pc.CreatedAt });
        });

        builder.Entity<UserFollow>(entity =>
        {
            entity.HasKey(f => new { f.FollowerId, f.FolloweeId });

            entity.HasOne<ApplicationUser>()
                .WithMany(u => u.Followings)
                .HasForeignKey(f => f.FollowerId);

            entity.HasOne<ApplicationUser>()
                .WithMany(u => u.Followers)
                .HasForeignKey(f => f.FolloweeId);
        });

        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(rt => rt.UserId);

            entity
                .HasIndex(rt => rt.TokenHash)
                .IsUnique();
        });

        builder.Entity<VerificationToken>(entity =>
        {
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(vt => vt.UserId);

            entity
                .HasIndex(vt => vt.Token)
                .IsUnique();

            // The latest token of one kind, for the resend cooldown.
            entity.HasIndex(vt => new { vt.UserId, vt.Type, vt.CreatedAt });
        });
    }
}
