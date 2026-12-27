using Domain.Entities;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NetTopologySuite.Geometries;

namespace Tests.Application.Features.Users;

/// <summary>An <see cref="ApplicationDbContext"/> on the InMemory provider: no spatial queries, ILike or raw SQL.</summary>
internal static class TestDb
{
    public static ApplicationDbContext Create(params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptors)
            .Options);

    public static ApplicationUser User(string id, string displayName = "") => new()
    {
        Id = id,
        UserName = id,
        DisplayName = string.IsNullOrEmpty(displayName) ? id : displayName,
        Email = $"{id}@test.dev",
        EmailConfirmed = true
    };

    /// <summary>Adds a post with a readable id, which only EF can set. The caller saves.</summary>
    public static void AddPost(
        this ApplicationDbContext db, string id, string authorId, string content = "c",
        Point? location = null, DateTime? createdAt = null, params PostPhoto[] photos)
    {
        var post = Post.Create(authorId, content, location, null, createdAt ?? DateTime.UtcNow);
        post.AddPhotos(photos);
        db.Entry(post).Property(p => p.Id).CurrentValue = id;
        db.Posts.Add(post);
    }
}
