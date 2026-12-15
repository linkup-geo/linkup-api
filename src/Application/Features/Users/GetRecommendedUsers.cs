using Application.Common.Interfaces;
using Application.Common.Results;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Users;

public sealed record GetRecommendedUsersQuery : IRequest<Result<List<RecommendedUserDto>>>;

public sealed record UserSummaryDto(string Id, string DisplayName);

/// <summary>Exactly one of the two counts is set: shared locations for nearby authors, followers for the fallback.</summary>
public sealed record RecommendedUserDto(UserSummaryDto User, int? SameLocationsCount, int? FollowersCount);

/// <summary>Authors who post near the current user's own posts first, then the most followed users.</summary>
public sealed class GetRecommendedUsersHandler(
    IApplicationDbContext db, IGeoQueries geoQueries, ICurrentUserService currentUser)
    : IRequestHandler<GetRecommendedUsersQuery, Result<List<RecommendedUserDto>>>
{
    private const int MaxCount = 20;
    private const double RadiusMeters = 5000;

    public async ValueTask<Result<List<RecommendedUserDto>>> Handle(GetRecommendedUsersQuery request, CancellationToken ct)
    {
        var userId = currentUser.Id;
        var recommended = new List<RecommendedUserDto>();

        if (userId is not null)
        {
            var nearby = await geoQueries.GetNearbyAuthorsAsync(userId, RadiusMeters, MaxCount, ct);
            var ids = nearby.Select(n => n.UserId).ToList();
            var users = await db.UserViews.Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, ct);

            recommended.AddRange(nearby
                .Where(n => users.ContainsKey(n.UserId))
                .Select(n => new RecommendedUserDto(
                    new UserSummaryDto(n.UserId, users[n.UserId].DisplayName), n.SameLocations, null)));
        }

        if (recommended.Count < MaxCount)
            recommended.AddRange(await GetMostFollowedAsync(userId, recommended, MaxCount - recommended.Count, ct));

        return recommended;
    }

    private async Task<List<RecommendedUserDto>> GetMostFollowedAsync(
        string? userId, List<RecommendedUserDto> alreadyRecommended, int take, CancellationToken ct)
    {
        var excluded = alreadyRecommended.Select(r => r.User.Id).ToList();
        if (userId is not null)
        {
            excluded.Add(userId);
            excluded.AddRange(await db.UserFollows
                .Where(f => f.FollowerId == userId)
                .Select(f => f.FolloweeId)
                .ToListAsync(ct));
        }

        var rows = await db.UserViews
            .Where(u => !excluded.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, Followers = db.UserFollows.Count(f => f.FolloweeId == u.Id) })
            .OrderByDescending(u => u.Followers)
            .ThenBy(u => u.Id)
            .Take(take)
            .ToListAsync(ct);

        return rows.Select(r => new RecommendedUserDto(new UserSummaryDto(r.Id, r.DisplayName), null, r.Followers)).ToList();
    }
}
