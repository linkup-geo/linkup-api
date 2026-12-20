using System.Security.Claims;
using Application.Common.Interfaces;
using Application.Common.Results;
using Application.Features.Auth;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Tests.Application.Features.Auth;

public class LoginCommandHandlerTests
{
    private readonly AuthTestContext _t = new();

    private ValueTask<Result<global::Application.Common.DTOs.TokenPair>> Login(string password = "GoodPass123") =>
        new LoginCommandHandler(_t.Identity.Object, _t.Tokens.Object, _t.Db, _t.Jwt, _t.Time)
            .Handle(new LoginCommand { Email = AuthTestContext.Email, Password = password }, default);

    private void PasswordIsAccepted() =>
        _t.Identity.Setup(s => s.CheckPasswordAsync(AuthTestContext.Email, "GoodPass123"))
            .ReturnsAsync(Result.Success(AuthTestContext.UserId));

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenLoginFails()
    {
        _t.Identity.Setup(s => s.CheckPasswordAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Error.Unauthorized("Auth.InvalidCredentials", "Invalid credentials"));

        var result = await Login("Whatever1");

        Assert.Equal(ErrorType.Unauthorized, result.Error!.Type);
        Assert.Empty(_t.Db.RefreshTokens);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRefreshTokenIssuanceFails()
    {
        PasswordIsAccepted();
        _t.Save.WhenAdding = typeof(RefreshToken);

        await Assert.ThrowsAsync<DbUpdateException>(async () => await Login());
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenCredentialsValidAndTokenIssued()
    {
        PasswordIsAccepted();

        var result = await Login();

        Assert.Equal("access-token", result.Value.AccessToken);
        Assert.Equal("refresh-1", result.Value.RefreshToken);
        var stored = Assert.Single(_t.Db.RefreshTokens);
        Assert.Equal("hash:refresh-1", stored.TokenHash);
        Assert.Equal(_t.UtcNow.AddDays(7), stored.ExpiresAt);
    }
}

public class RegisterCommandHandlerTests
{
    private readonly AuthTestContext _t = new();

    public RegisterCommandHandlerTests()
    {
        _t.Identity.Setup(s => s.CreateAsync(AuthTestContext.Email, "User", "Password123"))
            .ReturnsAsync(Result.Success(AuthTestContext.UserId));
        _t.Identity.Setup(s => s.GenerateEmailConfirmationTokenAsync(AuthTestContext.UserId))
            .ReturnsAsync("confirm-token");
    }

    private ValueTask<Result<global::Application.Common.DTOs.TokenPair>> Register() =>
        new RegisterCommandHandler(
                _t.Identity.Object, _t.Tokens.Object, _t.Db, _t.Emails.Object, _t.Jwt, _t.Client, _t.Time)
            .Handle(new RegisterCommand { Email = AuthTestContext.Email, DisplayName = "User", Password = "Password123" }, default);

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenUserCreationFails()
    {
        _t.Identity.Setup(s => s.CreateAsync(AuthTestContext.Email, "User", "Password123"))
            .ReturnsAsync(Error.Conflict("Auth.EmailTaken", "Creation failed"));

        var result = await Register();

        Assert.Equal("Creation failed", result.Error!.Message);
        _t.Emails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenEmailConfirmationTokenGenerationFails()
    {
        _t.Identity.Setup(s => s.GenerateEmailConfirmationTokenAsync(AuthTestContext.UserId))
            .ThrowsAsync(new InvalidOperationException("Token error"));

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Register());
        _t.Emails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenSavingTokenFails()
    {
        _t.Save.WhenAdding = typeof(VerificationToken);

        await Assert.ThrowsAsync<DbUpdateException>(async () => await Register());
        _t.Emails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRefreshTokenFails()
    {
        _t.Save.WhenAdding = typeof(RefreshToken);

        await Assert.ThrowsAsync<DbUpdateException>(async () => await Register());
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenEverythingIsValid()
    {
        var result = await Register();

        Assert.Equal("access-token", result.Value.AccessToken);
        Assert.Equal("refresh-1", result.Value.RefreshToken);
        Assert.Equal(VerificationTokenType.EmailVerification, Assert.Single(_t.Db.VerificationTokens).Type);
        _t.Emails.Verify(e => e.Enqueue(It.Is<EmailMessage>(m =>
            m.To == AuthTestContext.Email
            && m.Subject == "Email verification"
            && m.ActionUrl == "https://app.test/confirm-email?verificationToken=" + AuthTestContext.Encode("confirm-token"))));
    }
}

public class LoginWithGoogleCommandHandlerTests
{
    private readonly AuthTestContext _t = new();

    private static readonly ClaimsPrincipal Principal = new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, "google-key"),
        new Claim(ClaimTypes.Email, AuthTestContext.Email)
    ], "Google"));

    private void SignInReturns(Result<ExternalSignIn> result) =>
        _t.Identity.Setup(s => s.SignInExternalAsync("Google", "google-key", AuthTestContext.Email, "Unknown"))
            .ReturnsAsync(result);

    private ValueTask<Result<string>> Login() =>
        new LoginWithGoogleCommandHandler(_t.Identity.Object, _t.Tokens.Object, _t.Db, _t.Jwt, _t.Time)
            .Handle(new LoginWithGoogleCommand(Principal), default);

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenGoogleLoginFails()
    {
        SignInReturns(Error.Failure("Auth.ExternalLoginFailed", "Google login failed"));

        var result = await Login();

        Assert.Equal("Google login failed", result.Error!.Message);
        Assert.Empty(_t.Db.RefreshTokens);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenRefreshTokenFails()
    {
        SignInReturns(new ExternalSignIn(AuthTestContext.UserId, false));
        _t.Save.WhenAdding = typeof(RefreshToken);

        await Assert.ThrowsAsync<DbUpdateException>(async () => await Login());
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenLoginAndRefreshTokenSucceed()
    {
        _t.AddRefreshToken("earlier");
        SignInReturns(new ExternalSignIn(AuthTestContext.UserId, false));

        var result = await Login();

        Assert.Equal("refresh-1", result.Value);
        Assert.All(_t.Db.RefreshTokens, t => Assert.False(t.IsRevoked));
    }

    [Fact]
    public async Task Handle_ShouldEndEarlierSessions_WhenTakingOverAnUnconfirmedAccount()
    {
        var strangers = _t.AddRefreshToken("strangers");
        SignInReturns(new ExternalSignIn(AuthTestContext.UserId, true));

        var result = await Login();

        Assert.True(strangers.IsRevoked);
        Assert.False(_t.Db.RefreshTokens.Single(t => t.TokenHash == $"hash:{result.Value}").IsRevoked);
    }
}
