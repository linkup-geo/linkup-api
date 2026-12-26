using Application.Common.Interfaces;
using Domain.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Posts;

internal static class PostQueryExtensions
{
    /// <summary>Posts older than the cursor "{createdAt:o}|{id}". An unreadable cursor is ignored.</summary>
    public static IQueryable<Post> AfterCursor(this IQueryable<Post> posts, string? cursor)
    {
        if (cursor?.Split('|') is not [var date, var id] ||
            !DateTime.TryParse(date, null, System.Globalization.DateTimeStyles.RoundtripKind, out var createdAt))
            return posts;

        return posts.Where(p =>
            p.CreatedAt < createdAt ||
            (p.CreatedAt == createdAt && string.Compare(p.Id, id) < 0));
    }

    /// <summary>Posts within the radius; no filter unless all three values are given.</summary>
    public static IQueryable<Post> Near(this IQueryable<Post> posts, double? latitude, double? longitude, double? radiusKm)
    {
        if (latitude is not { } lat || longitude is not { } lon || radiusKm is not { } radius)
            return posts;

        var center = GeoPoint.From(lat, lon);
        var meters = radius * 1000;
        return posts.Where(p => p.Location != null && p.Location.IsWithinDistance(center, meters));
    }

    /// <summary>
    /// Reads the posts with their photos, author, counts and "liked by me" in one query, keeping the order.
    /// </summary>
    public static async Task<List<PostDto>> ToPostDtosAsync(
        this IQueryable<Post> posts, IApplicationDbContext db, string? userId, CancellationToken ct)
    {
        var rows = await (
            from p in posts
            join u in db.UserViews on p.AuthorId equals u.Id
            select new
            {
                p.Id,
                p.Content,
                p.Location,
                p.Address,
                p.CreatedAt,
                Author = new { u.Id, u.DisplayName },
                ReactionCount = db.PostReactions.Count(r => r.PostId == p.Id),
                CommentCount = db.PostComments.Count(c => c.PostId == p.Id),
                IsLiked = userId != null && db.PostReactions.Any(r => r.PostId == p.Id && r.UserId == userId),
                Photos = p.PostPhotos
                    .OrderBy(ph => ph.Position).ThenBy(ph => ph.Id)
                    .Select(ph => new PostPhotoDto(ph.Id, ph.Url, ph.PublicId, ph.Width, ph.Height))
                    .ToList()
            }).ToListAsync(ct);

        // Coordinates are read from the point here, not in SQL: ST_X/ST_Y do not take geography.
        return rows.Select(r => new PostDto(
            r.Id,
            r.Content,
            r.Location?.Y,
            r.Location?.X,
            r.Address,
            r.ReactionCount,
            r.IsLiked,
            r.CommentCount,
            r.CreatedAt,
            r.Photos,
            new PostAuthorDto(r.Author.Id, r.Author.DisplayName))).ToList();
    }
}
