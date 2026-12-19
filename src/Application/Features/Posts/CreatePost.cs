using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Common;
using Domain.Entities;
using FluentValidation;
using Mediator;

namespace Application.Features.Posts;

/// <summary>Publishes a post and returns its id.</summary>
public sealed record CreatePostCommand(
    string Content,
    double? Latitude = null,
    double? Longitude = null,
    string? Address = null,
    IReadOnlyList<UploadedPhoto>? Photos = null) : IRequest<Result<string>>;

public sealed class CreatePostValidator : AbstractValidator<CreatePostCommand>
{
    public CreatePostValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content is required")
            .MinimumLength(5).WithMessage("Content is too short")
            .MaximumLength(300).WithMessage("Content is too long");
        RuleForEach(x => x.Photos).SetValidator(new UploadedPhotoValidator());
    }
}

public sealed class CreatePostHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IImageStorage storage,
    TimeProvider time)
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

        var uploads = request.Photos ?? [];
        if (!post.CanChangePhotos(uploads.Count, 0))
            return PostErrors.TooManyPhotos;

        var photos = await PhotoUploads.AcceptAsync(db, storage, uploads, ct);
        if (photos.Error is { } error)
            return error;

        post.AddPhotos(photos.Value);
        db.Posts.Add(post);
        await db.SaveChangesAsync(ct);

        return post.Id;
    }
}
