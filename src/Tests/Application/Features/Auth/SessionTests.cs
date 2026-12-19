using Application.Common.Results;
using Application.Features.Auth;
using Microsoft.Extensions.Logging.Abstractions;

namespace Tests.Application.Features.Auth;

public class RefreshTokenCommandHandlerTests
{
    private readonly AuthTestContext _t = new();

    private ValueTask<Result<global::Application.Common.DTOs.TokenPair>> Refresh(string token) =>
        new RefreshTokenCommandHandler(
                _t.Tokens.Object, _t.Db, _t.Jwt, _t.Time, NullLogger<RefreshTokenCommandHandler>.Instance)
            .Handle(new RefreshTokenCommand(token), default);

    [Fact]
    public async Task Handle_RevokesEverySessionOfTheUser_WhenARevokedTokenIsReused()
    {
        _t.AddRefreshToken("stolen", revoked: true);
        var other = _t.AddRefreshToken("other-device");
        var someoneElse = _t.AddRefreshToken("someone-else", userId: "u2");

        var result = await Refresh("stolen");

        Assert.Equal(ErrorType.Unauthorized, result.Error!.Type);
        Assert.True(other.IsRevoked);
        Assert.False(someoneElse.IsRevoked);
    }

    [Theory]
    [InlineData(29, false)]
    [InlineData(30, false)]
    [InlineData(31, true)]
    public async Task Handle_AcceptsAReplacedToken_OnlyWithinTheGracePeriod(int secondsAgo, bool endsSessions)
    {
        await AddReplacedTokenAsync();
        var other = _t.AddRefreshToken("other-device");
        _t.Time.Now = _t.Time.Now.AddSeconds(secondsAgo);

        var result = await Refresh("replaced");

        Assert.Equal(endsSessions, result.IsFailure);
        Assert.Equal(endsSessions, other.IsRevoked);
    }

    private async Task AddReplacedTokenAsync()
    {
        var replaced = _t.AddRefreshToken("replaced", revoked: true);
        _t.Db.Entry(replaced).Property(t => t.ReplacedAt).CurrentValue = _t.UtcNow;
        await _t.Db.SaveChangesAsync();
    }

    [Fact]
    public async Task Logout_AlsoStopsATokenReplacedMomentsAgo()
    {
        await AddReplacedTokenAsync();
        _t.AddRefreshToken("current");

        await new LogoutCommandHandler(_t.Db, _t.Tokens.Object, _t.Time).Handle(new LogoutCommand("current"), default);

        Assert.Equal(ErrorType.Unauthorized, (await Refresh("replaced")).Error!.Type);
    }

    [Fact]
    public async Task EndingAllSessions_AlsoStopsATokenReplacedMomentsAgo()
    {
        await AddReplacedTokenAsync();
        _t.AddRefreshToken("stolen", revoked: true);
        await Refresh("stolen");

        Assert.Equal(ErrorType.Unauthorized, (await Refresh("replaced")).Error!.Type);
    }

    [Fact]
    public async Task Handle_EndsAllSessions_WhenALoggedOutTokenComesBack()
    {
        _t.AddRefreshToken("mine");
        var other = _t.AddRefreshToken("other-device");
        await new LogoutCommandHandler(_t.Db, _t.Tokens.Object, _t.Time).Handle(new LogoutCommand("mine"), default);

        await Refresh("mine");

        Assert.True(other.IsRevoked);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("expired")]
    public async Task Handle_Rejects_UnknownOrExpiredTokens(string token)
    {
        _t.AddRefreshToken("expired", expiresInDays: -1);

        var result = await Refresh(token);

        Assert.Equal(ErrorType.Unauthorized, result.Error!.Type);
        Assert.Single(_t.Db.RefreshTokens);
    }

    [Fact]
    public async Task Logout_RevokesOnlyThatToken_AndCanBeRepeated()
    {
        var mine = _t.AddRefreshToken("mine");
        var other = _t.AddRefreshToken("other");
        var handler = new LogoutCommandHandler(_t.Db, _t.Tokens.Object, _t.Time);

        Assert.True((await handler.Handle(new LogoutCommand("mine"), default)).IsSuccess);
        Assert.True((await handler.Handle(new LogoutCommand("mine"), default)).IsSuccess);
        Assert.True((await handler.Handle(new LogoutCommand("nonsense"), default)).IsSuccess);

        Assert.True(mine.IsRevoked);
        Assert.False(other.IsRevoked);
    }
}

public class ReturnUrlTests
{
    [Theory]
    [InlineData("https://app.test", "https://app.test/")]
    [InlineData("https://APP.test/feed?x=1", "https://app.test/feed?x=1")]
    [InlineData("https://evil.example", "https://app.test")]
    [InlineData("https://app.test.evil.example", "https://app.test")]
    [InlineData("https://app.test@evil.example", "https://app.test")]
    [InlineData("http://app.test", "https://app.test")]
    [InlineData("https://app.test:8443", "https://app.test")]
    [InlineData("//evil.example", "https://app.test")]
    [InlineData("/feed", "https://app.test")]
    [InlineData("javascript:alert(1)", "https://app.test")]
    [InlineData(null, "https://app.test")]
    public void Sanitize_KeepsOnlyTheClientOrigin(string? returnUrl, string expected) =>
        Assert.Equal(expected, ReturnUrl.Sanitize(returnUrl, "https://app.test"));
}
