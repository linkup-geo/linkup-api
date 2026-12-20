// Qualified: the old Application.Common.Result (still used by Auth) would win over a using directive.

namespace Application.Common.Interfaces;

public sealed record StoredImage(string Url, string PublicId);

public interface IImageStorage
{
    Task<Results.Result<StoredImage>> UploadAsync(Stream content, string fileName, CancellationToken ct);
    Task DeleteAsync(string publicId, CancellationToken ct);
}
