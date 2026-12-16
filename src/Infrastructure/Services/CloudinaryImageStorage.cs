using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Common.Results;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Error = Application.Common.Results.Error;

namespace Infrastructure.Services;

public class CloudinaryImageStorage(IOptions<CloudinaryOptions> options, ILogger<CloudinaryImageStorage> logger)
    : IImageStorage
{
    private readonly Cloudinary _cloudinary = new(new Account(
        options.Value.CloudName,
        options.Value.ApiKey,
        options.Value.ApiSecret));

    public async Task<Result<StoredImage>> UploadAsync(Stream content, string fileName, CancellationToken ct)
    {
        var result = await _cloudinary.UploadAsync(new ImageUploadParams
        {
            File = new FileDescription(fileName, content),
            Folder = "posts",
            PublicId = Guid.NewGuid().ToString("N"),
            Overwrite = false
        }, ct);

        if (result.StatusCode == System.Net.HttpStatusCode.OK)
            return new StoredImage(result.SecureUrl.ToString(), result.PublicId);

        logger.LogError("Cloudinary upload failed with {Status}: {Message}", result.StatusCode, result.Error?.Message);

        // Cloudinary is the real image parser: a 400 means it could not decode the file.
        return result.StatusCode == System.Net.HttpStatusCode.BadRequest
            ? Error.Validation("Images.Rejected", "One of the files is not a valid image")
            : Error.Failure("Images.UploadFailed", "The image could not be uploaded");
    }

    public async Task DeleteAsync(string publicId, CancellationToken ct)
    {
        // The SDK's destroy call takes no cancellation token.
        var result = await _cloudinary.DestroyAsync(new DeletionParams(publicId));

        if (result.Error is not null)
            logger.LogWarning("Cloudinary could not delete {PublicId}: {Message}", publicId, result.Error.Message);
    }
}
