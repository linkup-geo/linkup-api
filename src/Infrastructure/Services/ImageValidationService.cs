using Application.Common.Interfaces;

namespace Infrastructure.Services;

/// <summary>
/// Dependency-free magic-byte check. It does not parse the image; Cloudinary decodes and
/// re-validates the file on upload, so it stays the real image parser outside our process.
/// </summary>
public class ImageValidationService : IImageValidationService
{
    private const int HeaderLength = 12;

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Gif87 = "GIF87a"u8.ToArray();
    private static readonly byte[] Gif89 = "GIF89a"u8.ToArray();
    private static readonly byte[] Riff = "RIFF"u8.ToArray();
    private static readonly byte[] Webp = "WEBP"u8.ToArray();

    public bool IsValidImage(Stream fileStream)
    {
        if (!fileStream.CanRead || !fileStream.CanSeek)
            return false;

        Span<byte> header = stackalloc byte[HeaderLength];
        int read;

        try
        {
            fileStream.Position = 0;
            read = fileStream.ReadAtLeast(header, HeaderLength, throwOnEndOfStream: false);
        }
        catch (IOException)
        {
            return false;
        }
        finally
        {
            if (fileStream.CanSeek)
                fileStream.Position = 0;
        }

        var data = header[..read];

        return data.StartsWith(Jpeg)
               || data.StartsWith(Png)
               || data.StartsWith(Gif87)
               || data.StartsWith(Gif89)
               || (data.Length == HeaderLength && data.StartsWith(Riff) && data.Slice(8, 4).SequenceEqual(Webp));
    }
}
