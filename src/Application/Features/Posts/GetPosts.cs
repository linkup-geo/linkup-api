using System.Globalization;
using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Common.Paging;
using Application.Common.Results;
using Domain.Enums;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.Options;

namespace Application.Features.Posts;

/// <summary>One page of a feed. <paramref name="AuthorId"/> only narrows the recent feed.</summary>
public sealed record GetPostsQuery(
    PostSortType Sort = PostSortType.Recent,
    double? Latitude = null,
    double? Longitude = null,
    double? RadiusKm = null,
    string? AuthorId = null,
    string? Cursor = null,
    int PageSize = 10) : IRequest<Result<CursorPage<PostDto>>>;

public sealed class GetPostsValidator : AbstractValidator<GetPostsQuery>
{
    public GetPostsValidator()
    {
        RuleFor(x => x.RadiusKm)
            .GreaterThan(0)
            .When(x => x.RadiusKm.HasValue)
            .WithMessage("Radius must be greater than 0");

        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
    }
}

/// <summary>
/// Recent and following page by "{createdAt:o}|{id}". Top is ordered by likes, then comments, so it pages
/// by offset.
/// </summary>
public sealed class GetPostsHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    TimeProvider time,
    IOptions<PostOptions> options)
    : IRequestHandler<GetPostsQuery, Result<CursorPage<PostDto>>>
{
    public async ValueTask<Result<CursorPage<PostDto>>> Handle(GetPostsQuery request, CancellationToken ct)
    {
        var userId = currentUser.Id;
        if (request.Sort == PostSortType.Following && userId is null)
            return new CursorPage<PostDto>([], null);

        var posts = db.Posts.Near(request.Latitude, request.Longitude, request.RadiusKm);
        var offset = 0;

        if (request.Sort == PostSortType.Top)
        {
            if (int.TryParse(request.Cursor, CultureInfo.InvariantCulture, out var parsed) && parsed > 0)
                offset = parsed;

            var since = time.GetUtcNow().UtcDateTime.AddDays(-options.Value.TopPostsRangeDays);
            posts = posts
                .Where(p => p.CreatedAt >= since)
                .OrderByDescending(p => db.PostReactions.Count(r => r.PostId == p.Id))
                .ThenByDescending(p => db.PostComments.Count(c => c.PostId == p.Id))
                .ThenByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Skip(offset);
        }
        else
        {
            if (request.Sort == PostSortType.Following)
                posts = posts.Where(p => db.UserFollows.Any(f => f.FollowerId == userId && f.FolloweeId == p.AuthorId));
            else if (request.AuthorId is not null)
                posts = posts.Where(p => p.AuthorId == request.AuthorId);

            posts = posts
                .AfterCursor(request.Cursor)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id);
        }

        var items = await posts.Take(request.PageSize).ToPostDtosAsync(db, userId, ct);

        string? nextCursor = null;
        if (items.Count == request.PageSize)
            nextCursor = request.Sort == PostSortType.Top
                ? (offset + request.PageSize).ToString(CultureInfo.InvariantCulture)
                : $"{items[^1].CreatedAt:o}|{items[^1].Id}";

        return new CursorPage<PostDto>(items, nextCursor);
    }
}
