using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Entities;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Comments;

/// <summary>Adds a comment (or a reply, when <paramref name="RepliedTo"/> is set) and returns the new comment id.</summary>
public sealed record CreateCommentCommand(string PostId, string Content, string? RepliedTo) : IRequest<Result<string>>;

public sealed class CreateCommentValidator : AbstractValidator<CreateCommentCommand>
{
    public CreateCommentValidator()
    {
        RuleFor(x => x.PostId).NotEmpty();
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content is required")
            .MinimumLength(3).WithMessage("Content is too short")
            .MaximumLength(300).WithMessage("Content is too long");
    }
}

public sealed class CreateCommentHandler(IApplicationDbContext db, ICurrentUserService currentUser, TimeProvider time)
    : IRequestHandler<CreateCommentCommand, Result<string>>
{
    public async ValueTask<Result<string>> Handle(CreateCommentCommand request, CancellationToken ct)
    {
        var userId = currentUser.Id;
        if (userId is null)
            return Error.Unauthorized("Auth.Unauthorized", "You need to log in");

        if (!await db.Posts.AnyAsync(p => p.Id == request.PostId, ct))
            return CommentErrors.PostNotFound;

        var repliedTo = string.IsNullOrEmpty(request.RepliedTo) ? null : request.RepliedTo;
        if (repliedTo is not null &&
            !await db.PostComments.AnyAsync(c => c.Id == repliedTo && c.PostId == request.PostId, ct))
            return CommentErrors.InvalidReply;

        var comment = PostComment.Create(request.PostId, userId, request.Content, repliedTo, time.GetUtcNow().UtcDateTime);
        db.PostComments.Add(comment);
        await db.SaveChangesAsync(ct);

        return comment.Id;
    }
}
