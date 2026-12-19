using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Entities;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Comments;

/// <summary>Sets whether the current user likes the comment. Safe to repeat.</summary>
public sealed record ToggleCommentReactionCommand(string CommentId, bool IsLiked) : IRequest<Result>;

public sealed class ToggleCommentReactionValidator : AbstractValidator<ToggleCommentReactionCommand>
{
    public ToggleCommentReactionValidator() => RuleFor(x => x.CommentId).NotEmpty();
}

public sealed class ToggleCommentReactionHandler(IApplicationDbContext db, ICurrentUserService currentUser, TimeProvider time)
    : IRequestHandler<ToggleCommentReactionCommand, Result>
{
    public async ValueTask<Result> Handle(ToggleCommentReactionCommand request, CancellationToken ct)
    {
        var userId = currentUser.Id;
        if (userId is null)
            return Error.Unauthorized("Auth.Unauthorized", "You need to log in");

        if (!await db.PostComments.AnyAsync(c => c.Id == request.CommentId, ct))
            return CommentErrors.NotFound;

        var reaction = await db.PostCommentReactions
            .FirstOrDefaultAsync(r => r.PostCommentId == request.CommentId && r.UserId == userId, ct);

        if (request.IsLiked && reaction is null)
            db.PostCommentReactions.Add(new PostCommentReaction
            {
                PostCommentId = request.CommentId,
                UserId = userId,
                CreatedAt = time.GetUtcNow().UtcDateTime
            });
        else if (!request.IsLiked && reaction is not null)
            db.PostCommentReactions.Remove(reaction);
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
