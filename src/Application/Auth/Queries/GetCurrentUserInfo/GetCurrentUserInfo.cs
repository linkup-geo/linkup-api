using Application.Common;
using Application.Common.DTOs;
using Application.Common.Interfaces;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Auth.Queries.GetCurrentUserInfo;

public class GetCurrentUserInfoQuery : IRequest<Result<UserProfileDto>>
{
}

public class GetCurrentUserInfoQueryHandler(ICurrentUserService currentUserService, IApplicationDbContext db)
    : IRequestHandler<GetCurrentUserInfoQuery, Result<UserProfileDto>>
{
    public async ValueTask<Result<UserProfileDto>> Handle(GetCurrentUserInfoQuery request, CancellationToken ct)
    {
        var userId = currentUserService.Id!;

        var profile = await db.UserViews
            .Where(u => u.Id == userId)
            .Select(u => new UserProfileDto
            {
                Id = u.Id,
                DisplayName = u.DisplayName,
                Email = u.Email,
                IsVerified = u.EmailConfirmed,
                FollowersCount = db.UserFollows.Count(f => f.FolloweeId == u.Id),
                FollowingCount = db.UserFollows.Count(f => f.FollowerId == u.Id)
            })
            .FirstOrDefaultAsync(ct);

        return profile is null
            ? Result<UserProfileDto>.Failure("User not found")
            : Result<UserProfileDto>.Success(profile);
    }
}
