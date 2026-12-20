using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Common;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Application.Features.Posts;

/// <summary>Changes a post of the current user. Values left null stay as they are.</summary>
public sealed record EditPostCommand(
    string PostId,
    string? Content = null,
    double? Latitude = null,
    double? Longitude = null,
    string? Address = null,
    IReadOnlyList<FileUpload>? PhotosToAdd = null,
    IReadOnlyList<string>? PhotosToDelete = null) : IRequest<Result>;

public sealed class EditPostValidator : AbstractValidator<EditPostCommand>
{
    public EditPostValidator()
    {
        RuleFor(x => x.PostId).NotEmpty();

        When(x => x.Content != null, () =>
        {
            RuleFor(x => x.Content!)
                .NotEmpty().WithMessage("Content is required if provided.")
                .MinimumLength(5).WithMessage("Content is too short")
                .MaximumLength(300).WithMessage("Content is too long");
        });
    }
}

public sealed class EditPostHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    IImageStorage storage,
    IImageValidator validator,
    TimeProvider time,
    ILogger<EditPostHandler> logger)
    : IRequestHandler<EditPostCommand, Result>
{
    public async ValueTask<Result> Handle(EditPostCommand request, CancellationToken ct)
    {
        var post = await db.Posts.Include(p => p.PostPhotos).FirstOrDefaultAsync(p => p.Id == request.PostId, ct);
        if (post is null)
            return PostErrors.NotFound;

        if (post.AuthorId != currentUser.Id)
            return PostErrors.NotAuthor;

        var toDelete = request.PhotosToDelete?.Distinct().ToList() ?? [];
        var removed = post.PostPhotos.Where(p => toDelete.Contains(p.PublicId)).ToList();
        if (removed.Count != toDelete.Count)
            return PostErrors.PhotoNotInPost;

        var files = request.PhotosToAdd ?? [];
        if (!post.CanChangePhotos(files.Count, removed.Count))
            return PostErrors.TooManyPhotos;

        if (PhotoUploads.Validate(files, validator) is { } invalid)
            return invalid;

        var upload = await PhotoUploads.UploadAsync(storage, files, logger, ct);
        if (upload.Error is { } uploadError)
            return uploadError;

        post.Edit(
            request.Content,
            request is { Latitude: { } lat, Longitude: { } lon } ? GeoPoint.From(lat, lon) : null,
            request.Address,
            time.GetUtcNow().UtcDateTime);
        post.RemovePhotos(toDelete);
        post.AddPhotos(upload.Value);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            await PhotoUploads.DeleteAsync(storage, upload.Value, logger);
            throw;
        }

        // Only now, so that a failed save never leaves the post pointing at deleted images.
        await PhotoUploads.DeleteAsync(storage, removed, logger);

        return Result.Success();
    }
}
