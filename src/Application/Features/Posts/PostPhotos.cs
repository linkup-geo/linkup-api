using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Application.Features.Posts;

/// <summary>A photo the browser has uploaded. The size only reserves its place on the page.</summary>
public sealed record UploadedPhoto(string PublicId, long Version, string Signature, int Width, int Height);

public sealed class UploadedPhotoValidator : AbstractValidator<UploadedPhoto>
{
    private const int MaxSide = 100_000;

    public UploadedPhotoValidator()
    {
        RuleFor(x => x.PublicId).NotEmpty();
        RuleFor(x => x.Signature).NotEmpty();
        RuleFor(x => x.Width).InclusiveBetween(1, MaxSide);
        RuleFor(x => x.Height).InclusiveBetween(1, MaxSide);
    }
}

/// <summary>The photo steps shared by creating, editing and deleting a post.</summary>
internal static class PhotoUploads
{
    /// <summary>
    /// Checks that the storage vouches for every photo and that none is in use: deleting one post must not take
    /// a photo away from another. Photos of a refused request stay in the storage, so it can be sent again.
    /// </summary>
    public static async Task<Result<List<PostPhoto>>> AcceptAsync(
        IApplicationDbContext db, IImageStorage storage, IReadOnlyList<UploadedPhoto> uploads, CancellationToken ct)
    {
        var photos = new List<PostPhoto>();
        foreach (var upload in uploads)
        {
            if (storage.VerifyUpload(new UploadedImage(upload.PublicId, upload.Version, upload.Signature)) is not { } url)
                return PostErrors.InvalidPhoto;

            photos.Add(new PostPhoto
            {
                Url = url, PublicId = upload.PublicId, Width = upload.Width, Height = upload.Height
            });
        }

        var ids = photos.Select(p => p.PublicId).ToHashSet();
        if (ids.Count != photos.Count || await db.PostPhotos.AnyAsync(p => ids.Contains(p.PublicId), ct))
            return PostErrors.InvalidPhoto;

        return photos;
    }

    /// <summary>
    /// Best effort: a failure leaves an orphaned image and is only logged. It is not cancellable, because
    /// it runs after the database has been changed.
    /// </summary>
    public static async Task DeleteAsync(IImageStorage storage, IEnumerable<PostPhoto> photos, ILogger logger)
    {
        foreach (var photo in photos)
        {
            try
            {
                await storage.DeleteAsync(photo.PublicId, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not delete image {PublicId}", photo.PublicId);
            }
        }
    }
}
