using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Common.Results;
using Application.Features.Users;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Auth;

public class GetCurrentUserInfoQuery : IRequest<Result<UserProfileDto>>;

public class GetCurrentUserInfoQueryHandler(ICurrentUser currentUser, IApplicationDbContext db)
    : IRequestHandler<GetCurrentUserInfoQuery, Result<UserProfileDto>>
{
    public async ValueTask<Result<UserProfileDto>> Handle(GetCurrentUserInfoQuery request, CancellationToken ct)
    {
        var userId = currentUser.Id;
        if (userId is null)
            return AuthErrors.Unauthorized;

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

        return profile is null ? UserErrors.NotFound : profile;
    }
}
