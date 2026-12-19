using System.Net;
using Microsoft.AspNetCore.Http;
using Web.Infrastructure;

namespace Tests.Web;

public class UiServerTests
{
    private static readonly string Secret = new('s', 32);
    private readonly UiServer _uiServer = new(Secret, "https://linkup.test");

    private DefaultHttpContext Apply(string? secret, string? clientIp)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.1");
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("api.internal");
        context.Request.Headers[UiServer.SecretHeader] = secret;
        context.Request.Headers[UiServer.ClientIpHeader] = clientIp;
        _uiServer.Apply(context);
        return context;
    }

    [Fact]
    public void WithTheSecret_TheRequestBelongsToTheBrowser()
    {
        var context = Apply(Secret, "203.0.113.7");

        Assert.Equal("203.0.113.7", context.Connection.RemoteIpAddress!.ToString());
        Assert.Equal("https://linkup.test", $"{context.Request.Scheme}://{context.Request.Host}");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong")]
    public void WithoutTheSecret_NothingIsBelieved(string? secret)
    {
        var context = Apply(secret, "203.0.113.7");

        Assert.Equal("10.0.0.1", context.Connection.RemoteIpAddress!.ToString());
        Assert.Equal("http://api.internal", $"{context.Request.Scheme}://{context.Request.Host}");
    }

    [Fact]
    public void AnUnreadableAddress_KeepsTheRealOne() =>
        Assert.Equal("10.0.0.1", Apply(Secret, "nonsense").Connection.RemoteIpAddress!.ToString());

    [Fact]
    public void TheSecret_DoesNotTravelFurther() =>
        Assert.False(Apply(Secret, "203.0.113.7").Request.Headers.ContainsKey(UiServer.SecretHeader));

    [Fact]
    public void AShortSecret_StopsTheStart() =>
        Assert.Throws<InvalidOperationException>(() => new UiServer("short", "https://linkup.test"));
}
