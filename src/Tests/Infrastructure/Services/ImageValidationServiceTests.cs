using System.Text;
using Infrastructure.Services;

namespace Tests.Infrastructure.Services;

public class ImageValidationServiceTests
{
    private readonly ImageValidationService _sut = new();

    private static MemoryStream Stream(params byte[] bytes) => new(bytes);

    private static byte[] Pad(byte[] head, int total = 32) =>
        head.Concat(new byte[Math.Max(0, total - head.Length)]).ToArray();

    [Fact]
    public void Accepts_Jpeg() =>
        Assert.True(_sut.IsValidImage(Stream(Pad([0xFF, 0xD8, 0xFF, 0xE0]))));

    [Fact]
    public void Accepts_Png() =>
        Assert.True(_sut.IsValidImage(Stream(Pad([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))));

    [Theory]
    [InlineData("GIF87a")]
    [InlineData("GIF89a")]
    public void Accepts_Gif(string magic) =>
        Assert.True(_sut.IsValidImage(Stream(Pad(Encoding.ASCII.GetBytes(magic)))));

    [Fact]
    public void Accepts_Webp()
    {
        var bytes = Encoding.ASCII.GetBytes("RIFF").Concat(new byte[4]).Concat(Encoding.ASCII.GetBytes("WEBP")).ToArray();
        Assert.True(_sut.IsValidImage(Stream(Pad(bytes))));
    }

    [Fact]
    public void Rejects_RiffThatIsNotWebp()
    {
        var bytes = Encoding.ASCII.GetBytes("RIFF").Concat(new byte[4]).Concat(Encoding.ASCII.GetBytes("WAVE")).ToArray();
        Assert.False(_sut.IsValidImage(Stream(Pad(bytes))));
    }

    [Fact]
    public void Rejects_Text() =>
        Assert.False(_sut.IsValidImage(Stream(Encoding.UTF8.GetBytes("<html>not an image at all</html>"))));

    [Fact]
    public void Rejects_Empty() =>
        Assert.False(_sut.IsValidImage(Stream()));

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8 })]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47 })]
    [InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38 })]
    public void Rejects_TruncatedHeader(byte[] bytes) =>
        Assert.False(_sut.IsValidImage(Stream(bytes)));

    [Fact]
    public void Rejects_TruncatedWebp() =>
        Assert.False(_sut.IsValidImage(Stream(Encoding.ASCII.GetBytes("RIFF\0\0\0\0WEB"))));

    [Fact]
    public void ResetsPosition_AfterCheck()
    {
        var stream = Stream(Pad([0xFF, 0xD8, 0xFF]));
        _sut.IsValidImage(stream);
        Assert.Equal(0, stream.Position);
    }
}
