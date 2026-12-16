using Application.Common.Models;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Post> Posts { get; }
    DbSet<PostPhoto> PostPhotos { get; }
    DbSet<PostReaction> PostReactions { get; }
    DbSet<PostComment> PostComments { get; }
    DbSet<PostCommentReaction> PostCommentReactions { get; }
    DbSet<UserFollow> UserFollows { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<VerificationToken> VerificationTokens { get; }

    /// <summary>
    /// The accounts, as a query. Named <c>UserViews</c> because <c>Users</c> belongs to the Identity context.
    /// </summary>
    IQueryable<UserView> UserViews { get; }

    /// <summary>For the few use cases that need an explicit transaction.</summary>
    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
