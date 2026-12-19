using System.Globalization;
using Application.Common.Interfaces;
using Application.Common.Options;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

/// <summary>
/// Browsers upload straight to Cloudinary, so photos never pass through our servers. Cloudinary decodes every
/// image, refuses other files and enforces the account's size limit.
/// </summary>
public class CloudinaryImageStorage(
    IOptions<CloudinaryOptions> options, TimeProvider time, ILogger<CloudinaryImageStorage> logger) : IImageStorage
{
    private const string Folder = "posts/";

    private readonly Cloudinary _cloudinary = new(new Account(
        options.Value.CloudName,
        options.Value.ApiKey,
        options.Value.ApiSecret));

    public IReadOnlyList<ImageUploadPermit> CreateUploadPermits(int count) =>
        Enumerable.Range(0, count).Select(_ => CreateUploadPermit()).ToList();

    private ImageUploadPermit CreateUploadPermit()
    {
        var fields = new Dictionary<string, string>
        {
            ["allowed_formats"] = "jpg,png,gif,webp",
            ["overwrite"] = "false",
            ["public_id"] = Folder + Guid.NewGuid().ToString("N"),
            // Cloudinary accepts the signature for an hour from this moment.
            ["timestamp"] = time.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)
        };
        fields["signature"] = _cloudinary.Api.SignParameters(fields.ToDictionary(f => f.Key, f => (object)f.Value));
        fields["api_key"] = options.Value.ApiKey;

        return new ImageUploadPermit(_cloudinary.Api.ApiUrlImgUpV.BuildUrl(), fields);
    }

    public string? VerifyUpload(UploadedImage image)
    {
        var version = image.Version.ToString(CultureInfo.InvariantCulture);
        return image.PublicId.StartsWith(Folder, StringComparison.Ordinal)
               && _cloudinary.Api.VerifyApiResponseSignature(image.PublicId, version, image.Signature)
            ? _cloudinary.Api.UrlImgUp.Secure().Version(version).BuildUrl(image.PublicId)
            : null;
    }

    public async Task DeleteAsync(string publicId, CancellationToken ct)
    {
        // The SDK's destroy call takes no cancellation token.
        var result = await _cloudinary.DestroyAsync(new DeletionParams(publicId));

        if (result.Error is not null)
            logger.LogWarning("Cloudinary could not delete {PublicId}: {Message}", publicId, result.Error.Message);
    }
}
