using Application.Common.Interfaces;
using Application.Common.Results;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Users;

public sealed record GetUserQuery(string UserId) : IRequest<Result<PublicProfileDto>>;

/// <summary>A user as anyone can see them: no email.</summary>
public sealed record PublicProfileDto(
    string Id, string DisplayName, bool IsVerified, int FollowersCount, int FollowingCount, bool IsFollowing);

public sealed class GetUserValidator : AbstractValidator<GetUserQuery>
{
    public GetUserValidator() => RuleFor(x => x.UserId).NotEmpty();
}

public sealed class GetUserHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<GetUserQuery, Result<PublicProfileDto>>
{
    public async ValueTask<Result<PublicProfileDto>> Handle(GetUserQuery request, CancellationToken ct)
    {
        var currentUserId = currentUser.Id;

        var profile = await db.UserViews
            .Where(u => u.Id == request.UserId)
            .Select(u => new PublicProfileDto(
                u.Id,
                u.DisplayName,
                u.EmailConfirmed,
                db.UserFollows.Count(f => f.FolloweeId == u.Id),
                db.UserFollows.Count(f => f.FollowerId == u.Id),
                currentUserId != null && db.UserFollows.Any(f => f.FolloweeId == u.Id && f.FollowerId == currentUserId)))
            .FirstOrDefaultAsync(ct);

        return profile is null ? UserErrors.NotFound : profile;
    }
}
