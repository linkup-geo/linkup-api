using Application.Common.Interfaces;
using Application.Common.Results;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Comments;

public sealed record GetCommentsQuery(string PostId) : IRequest<Result<List<CommentDto>>>;

public sealed record CommentAuthorDto(string Id, string DisplayName);

public sealed record CommentDto(
    string Id,
    string Content,
    string PostId,
    CommentAuthorDto Author,
    int ReactionCount,
    bool IsLikedByCurrentUser,
    string? RepliedTo,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed class GetCommentsValidator : AbstractValidator<GetCommentsQuery>
{
    public GetCommentsValidator() => RuleFor(x => x.PostId).NotEmpty();
}

/// <summary>The comments of a post, newest first, with author, like count and "liked by me" in one query.</summary>
public sealed class GetCommentsHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<GetCommentsQuery, Result<List<CommentDto>>>
{
    public async ValueTask<Result<List<CommentDto>>> Handle(GetCommentsQuery request, CancellationToken ct)
    {
        var userId = currentUser.Id;

        return await (
            from c in db.PostComments
            where c.PostId == request.PostId
            join u in db.UserViews on c.AuthorId equals u.Id
            orderby c.CreatedAt descending, c.Id
            select new CommentDto(
                c.Id,
                c.Content,
                c.PostId,
                new CommentAuthorDto(u.Id, u.DisplayName),
                db.PostCommentReactions.Count(r => r.PostCommentId == c.Id),
                userId != null && db.PostCommentReactions.Any(r => r.PostCommentId == c.Id && r.UserId == userId),
                c.RepliedTo,
                c.CreatedAt,
                c.UpdatedAt))
            .ToListAsync(ct);
    }
}
