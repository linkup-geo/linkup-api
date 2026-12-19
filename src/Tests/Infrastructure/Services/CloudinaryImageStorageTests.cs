using System.Security.Cryptography;
using System.Text;
using Application.Common.Interfaces;
using Application.Common.Options;
using Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Tests.Infrastructure.Services;

/// <summary>Signatures are computed here by hand, following Cloudinary's documentation.</summary>
public class CloudinaryImageStorageTests
{
    private const string Secret = "abcd";

    private readonly CloudinaryImageStorage _storage = new(
        Options.Create(new CloudinaryOptions { CloudName = "demo", ApiKey = "1234", ApiSecret = Secret }),
        TimeProvider.System, NullLogger<CloudinaryImageStorage>.Instance);

    private static string Sign(string parameters) =>
        Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(parameters + Secret)));

    [Fact]
    public void Permits_AreSignedAndUnique()
    {
        var permits = _storage.CreateUploadPermits(2);

        var fields = permits[0].Fields;
        Assert.Equal("https://api.cloudinary.com/v1_1/demo/image/upload", permits[0].Url);
        Assert.Equal("1234", fields["api_key"]);
        Assert.Equal(
            Sign($"allowed_formats={fields["allowed_formats"]}&overwrite=false" +
                 $"&public_id={fields["public_id"]}&timestamp={fields["timestamp"]}"),
            fields["signature"]);
        Assert.NotEqual(fields["public_id"], permits[1].Fields["public_id"]);
        Assert.DoesNotContain(Secret, fields.Values);
    }

    [Fact]
    public void SignedUpload_GetsItsAddress() =>
        Assert.Equal(
            "https://res.cloudinary.com/demo/image/upload/v1315060510/posts/sample",
            _storage.VerifyUpload(new UploadedImage(
                "posts/sample", 1315060510, Sign("public_id=posts/sample&version=1315060510"))));

    [Fact]
    public void ForgedOrForeignUpload_IsRefused()
    {
        Assert.Null(_storage.VerifyUpload(new UploadedImage("posts/sample", 1315060510, "forged")));
        Assert.Null(_storage.VerifyUpload(new UploadedImage(
            "avatars/sample", 1315060510, Sign("public_id=avatars/sample&version=1315060510"))));
        // The permit's own signature is not a receipt.
        var fields = _storage.CreateUploadPermits(1)[0].Fields;
        Assert.Null(_storage.VerifyUpload(new UploadedImage(
            fields["public_id"], long.Parse(fields["timestamp"]), fields["signature"])));
    }
}
