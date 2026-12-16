using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Common;
using Domain.Entities;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Application.Features.Posts;

/// <summary>Publishes a post and returns its id.</summary>
public sealed record CreatePostCommand(
    string Content,
    double? Latitude = null,
    double? Longitude = null,
    string? Address = null,
    IReadOnlyList<FileUpload>? Photos = null) : IRequest<Result<string>>;

public sealed class CreatePostValidator : AbstractValidator<CreatePostCommand>
{
    public CreatePostValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content is required")
            .MinimumLength(5).WithMessage("Content is too short")
            .MaximumLength(300).WithMessage("Content is too long");
    }
}

public sealed class CreatePostHandler(
    IApplicationDbContext db,
    ICurrentUserService currentUser,
    IImageStorage storage,
    IImageValidator validator,
    TimeProvider time,
    ILogger<CreatePostHandler> logger)
    : IRequestHandler<CreatePostCommand, Result<string>>
{
    public async ValueTask<Result<string>> Handle(CreatePostCommand request, CancellationToken ct)
    {
        var userId = currentUser.Id;
        if (userId is null)
            return Error.Unauthorized("Auth.Unauthorized", "You need to log in");

        var post = Post.Create(
            userId,
            request.Content,
            request is { Latitude: { } lat, Longitude: { } lon } ? GeoPoint.From(lat, lon) : null,
            request.Address,
            time.GetUtcNow().UtcDateTime);

        var files = request.Photos ?? [];
        if (!post.CanChangePhotos(files.Count, 0))
            return PostErrors.TooManyPhotos;

        if (PhotoUploads.Validate(files, validator) is { } invalid)
            return invalid;

        var upload = await PhotoUploads.UploadAsync(storage, files, logger, ct);
        if (upload.Error is { } uploadError)
            return uploadError;

        post.AddPhotos(upload.Value);
        db.Posts.Add(post);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            await PhotoUploads.DeleteAsync(storage, upload.Value, logger);
            throw;
        }

        return post.Id;
    }
}
