using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Constants;
using Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Application.Features.Posts;

/// <summary>A file received from the client, not yet checked. The caller owns the stream.</summary>
public sealed record FileUpload(Stream Content, string FileName, string ContentType);

/// <summary>The photo steps shared by creating, editing and deleting a post.</summary>
internal static class PhotoUploads
{
    public static Error? Validate(IReadOnlyList<FileUpload> files, IImageValidator validator)
    {
        foreach (var file in files)
        {
            if (file.Content.Length > PostConstants.MaxPhotoSizeBytes)
                return PostErrors.PhotoTooLarge;

            if (!validator.IsValidImage(file.Content))
                return PostErrors.InvalidImage;
        }

        return null;
    }

    /// <summary>Uploads all files, or none: a failure removes the ones already uploaded.</summary>
    public static async Task<Result<List<PostPhoto>>> UploadAsync(
        IImageStorage storage, IReadOnlyList<FileUpload> files, ILogger logger, CancellationToken ct)
    {
        var photos = new List<PostPhoto>();
        var completed = false;

        try
        {
            foreach (var file in files)
            {
                var upload = await storage.UploadAsync(file.Content, file.FileName, ct);
                if (upload.Error is { } error)
                    return error;

                photos.Add(new PostPhoto { Url = upload.Value.Url, PublicId = upload.Value.PublicId });
            }

            completed = true;
            return photos;
        }
        finally
        {
            if (!completed)
                await DeleteAsync(storage, photos, logger);
        }
    }

    /// <summary>
    /// Best effort: a failure is logged and leaves an orphaned image. Deliberately not cancellable, because
    /// it runs after the database has been changed, or to undo uploads of a request that was aborted.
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
