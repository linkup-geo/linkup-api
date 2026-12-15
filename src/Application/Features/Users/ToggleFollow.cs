using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Entities;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Users;

/// <summary>Sets whether the current user follows <paramref name="FolloweeId"/>. Safe to repeat.</summary>
public sealed record ToggleFollowCommand(string FolloweeId, bool IsFollowed) : IRequest<Result>;

public sealed class ToggleFollowValidator : AbstractValidator<ToggleFollowCommand>
{
    public ToggleFollowValidator() => RuleFor(x => x.FolloweeId).NotEmpty();
}

public sealed class ToggleFollowHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<ToggleFollowCommand, Result>
{
    public async ValueTask<Result> Handle(ToggleFollowCommand request, CancellationToken ct)
    {
        var followerId = currentUser.Id;
        if (followerId is null)
            return Error.Unauthorized("Auth.Unauthorized", "You need to log in");

        if (followerId == request.FolloweeId)
            return UserErrors.CannotFollowSelf;

        if (!await db.UserViews.AnyAsync(u => u.Id == request.FolloweeId, ct))
            return UserErrors.NotFound;

        var relation = await db.UserFollows
            .FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FolloweeId == request.FolloweeId, ct);

        if (request.IsFollowed && relation is null)
            db.UserFollows.Add(UserFollow.Create(followerId, request.FolloweeId));
        else if (!request.IsFollowed && relation is not null)
            db.UserFollows.Remove(relation);
        else
            return Result.Success();

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (request.IsFollowed)
        {
            // A concurrent request created the same follow; the end state is what was asked for.
        }

        return Result.Success();
    }
}
