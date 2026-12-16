using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Entities;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Posts;

/// <summary>Sets whether the current user likes the post. Safe to repeat.</summary>
public sealed record TogglePostReactionCommand(string PostId, bool IsLiked) : IRequest<Result>;

public sealed class TogglePostReactionValidator : AbstractValidator<TogglePostReactionCommand>
{
    public TogglePostReactionValidator() => RuleFor(x => x.PostId).NotEmpty();
}

public sealed class TogglePostReactionHandler(IApplicationDbContext db, ICurrentUserService currentUser, TimeProvider time)
    : IRequestHandler<TogglePostReactionCommand, Result>
{
    public async ValueTask<Result> Handle(TogglePostReactionCommand request, CancellationToken ct)
    {
        var userId = currentUser.Id;
        if (userId is null)
            return Error.Unauthorized("Auth.Unauthorized", "You need to log in");

        if (!await db.Posts.AnyAsync(p => p.Id == request.PostId, ct))
            return PostErrors.NotFound;

        var reaction = await db.PostReactions
            .FirstOrDefaultAsync(r => r.PostId == request.PostId && r.UserId == userId, ct);

        if (request.IsLiked && reaction is null)
            db.PostReactions.Add(new PostReaction
            {
                PostId = request.PostId,
                UserId = userId,
                CreatedAt = time.GetUtcNow().UtcDateTime
            });
        else if (!request.IsLiked && reaction is not null)
            db.PostReactions.Remove(reaction);
        else
            return Result.Success();

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException) when (request.IsLiked)
        {
            // A concurrent request added the same like; the end state is what was asked for.
        }

        return Result.Success();
    }
}
