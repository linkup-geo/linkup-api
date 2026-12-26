namespace Application.Common.Interfaces;

/// <summary>Lets a browser upload one image: a form with these fields and a "file", sent to the address.</summary>
public sealed record ImageUploadPermit(string Url, IReadOnlyDictionary<string, string> Fields);

/// <summary>What the storage told the browser about an uploaded image, with the storage's signature.</summary>
public sealed record UploadedImage(string PublicId, long Version, string Signature);

public interface IImageStorage
{
    /// <summary>Each permit allows one image with a name chosen here and expires within an hour.</summary>
    IReadOnlyList<ImageUploadPermit> CreateUploadPermits(int count);

    /// <summary>The public address of the image, or null when the storage didn't sign this upload.</summary>
    string? VerifyUpload(UploadedImage image);

    Task DeleteAsync(string publicId, CancellationToken ct);
}
