using Application.Common.Interfaces;
using Application.Common.Results;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Comments;

public sealed record DeleteCommentCommand(string PostId, string CommentId) : IRequest<Result>;

public sealed class DeleteCommentValidator : AbstractValidator<DeleteCommentCommand>
{
    public DeleteCommentValidator()
    {
        RuleFor(x => x.PostId).NotEmpty();
        RuleFor(x => x.CommentId).NotEmpty();
    }
}

public sealed class DeleteCommentHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<DeleteCommentCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteCommentCommand request, CancellationToken ct)
    {
        var comment = await db.PostComments
            .FirstOrDefaultAsync(c => c.Id == request.CommentId && c.PostId == request.PostId, ct);
        if (comment is null)
            return CommentErrors.NotFound;

        if (comment.AuthorId != currentUser.Id)
            return CommentErrors.NotAuthor;

        db.PostComments.Remove(comment);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
