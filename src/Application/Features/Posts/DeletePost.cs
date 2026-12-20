using Application.Common.Interfaces;
using Application.Common.Results;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Application.Features.Posts;

public sealed record DeletePostCommand(string PostId) : IRequest<Result>;

public sealed class DeletePostValidator : AbstractValidator<DeletePostCommand>
{
    public DeletePostValidator() => RuleFor(x => x.PostId).NotEmpty();
}

public sealed class DeletePostHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    IImageStorage storage,
    ILogger<DeletePostHandler> logger)
    : IRequestHandler<DeletePostCommand, Result>
{
    public async ValueTask<Result> Handle(DeletePostCommand request, CancellationToken ct)
    {
        var post = await db.Posts.Include(p => p.PostPhotos).FirstOrDefaultAsync(p => p.Id == request.PostId, ct);
        if (post is null)
            return PostErrors.NotFound;

        if (post.AuthorId != currentUser.Id)
            return PostErrors.NotAuthor;

        var photos = post.PostPhotos.ToList();

        // The row goes first: an orphaned image is harmless, a post without its images is not.
        db.Posts.Remove(post);
        await db.SaveChangesAsync(ct);
        await PhotoUploads.DeleteAsync(storage, photos, logger);

        return Result.Success();
    }
}
