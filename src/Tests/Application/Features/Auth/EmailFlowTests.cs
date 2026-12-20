using Application.Common.Interfaces;
using Application.Common.Results;
using Application.Features.Auth;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Tests.Application.Features.Auth;

public class ForgotPasswordCommandHandlerTests
{
    private readonly AuthTestContext _t = new();

    public ForgotPasswordCommandHandlerTests()
    {
        _t.Identity.Setup(s => s.FindIdByEmailAsync(AuthTestContext.Email)).ReturnsAsync(AuthTestContext.UserId);
        _t.Identity.Setup(s => s.GeneratePasswordResetTokenAsync(AuthTestContext.UserId)).ReturnsAsync("reset-token");
    }

    private ValueTask<Result> Forgot(string email = AuthTestContext.Email) =>
        new ForgotPasswordCommandHandler(_t.Identity.Object, _t.Db, _t.Emails.Object, _t.Jwt, _t.Client, _t.Time)
            .Handle(new ForgotPasswordCommand { Email = email }, default);

    [Fact]
    public async Task Handle_ShouldSucceedSilently_WhenUserNotFound()
    {
        var result = await Forgot("nobody@test.dev");

        Assert.True(result.IsSuccess);
        Assert.Empty(_t.Db.VerificationTokens);
        _t.Emails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenCooldownActive()
    {
        _t.AddVerificationToken("earlier", VerificationTokenType.PasswordReset, createdSecondsAgo: 30);

        var result = await Forgot();

        Assert.Equal(ErrorType.TooManyRequests, result.Error!.Type);
        Assert.Contains("30 seconds", result.Error.Message);
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenTokenGenerationFails()
    {
        _t.Identity.Setup(s => s.GeneratePasswordResetTokenAsync(AuthTestContext.UserId))
            .ThrowsAsync(new InvalidOperationException("Token error"));

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Forgot());
        _t.Emails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenSavingTokenFails()
    {
        _t.Save.WhenAdding = typeof(VerificationToken);

        await Assert.ThrowsAsync<DbUpdateException>(async () => await Forgot());
        _t.Emails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenEverythingIsValid()
    {
        var result = await Forgot();

        Assert.True(result.IsSuccess);
        _t.Emails.Verify(e => e.Enqueue(It.Is<EmailMessage>(m =>
            m.Subject == "Password reset request"
            && m.ActionUrl == "https://app.test/reset-password?verificationToken=" + AuthTestContext.Encode("reset-token"))));
    }
}

public class ResendEmailVerificationCommandHandlerTests
{
    private readonly AuthTestContext _t = new();

    public ResendEmailVerificationCommandHandlerTests() =>
        _t.Identity.Setup(s => s.GenerateEmailConfirmationTokenAsync(AuthTestContext.UserId)).ReturnsAsync("tokenXYZ");

    private ValueTask<Result> Resend() =>
        new ResendEmailVerificationCommandHandler(
                _t.CurrentUser.Object, _t.Identity.Object, _t.Db, _t.Emails.Object, _t.Jwt, _t.Client, _t.Time)
            .Handle(new ResendEmailVerificationCommand(), default);

    [Fact]
    public async Task Handle_ReturnsFailure_WhenUserNotAuthorized()
    {
        _t.CurrentUser.Setup(x => x.Id).Returns((string?)null);

        Assert.Equal(ErrorType.Unauthorized, (await Resend()).Error!.Type);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_WhenUserNotFound()
    {
        _t.CurrentUser.Setup(x => x.Id).Returns("ghost");

        Assert.Equal(ErrorType.NotFound, (await Resend()).Error!.Type);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_WhenCooldownActive()
    {
        _t.AddVerificationToken("earlier", VerificationTokenType.EmailVerification, createdSecondsAgo: 30);

        Assert.Equal(ErrorType.TooManyRequests, (await Resend()).Error!.Type);
    }

    [Fact]
    public async Task Handle_ReturnsFailure_WhenTokenGenerationFails()
    {
        _t.Identity.Setup(s => s.GenerateEmailConfirmationTokenAsync(AuthTestContext.UserId))
            .ThrowsAsync(new InvalidOperationException("fail"));

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Resend());
        _t.Emails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_ReturnsFailure_WhenSaveVerificationTokenFails()
    {
        _t.Save.WhenAdding = typeof(VerificationToken);

        await Assert.ThrowsAsync<DbUpdateException>(async () => await Resend());
        _t.Emails.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_SuccessfullySendsEmail()
    {
        Assert.True((await Resend()).IsSuccess);

        _t.Emails.Verify(e => e.Enqueue(It.Is<EmailMessage>(m =>
            m.To == AuthTestContext.Email && m.Subject == "Confirm your email address")), Times.Once);
    }
}

public class ResetPasswordCommandHandlerTests
{
    private readonly AuthTestContext _t = new();

    private ValueTask<Result> Reset(string token) =>
        new ResetPasswordCommandHandler(_t.Identity.Object, _t.Db, _t.Time).Handle(
            new ResetPasswordCommand { VerificationToken = AuthTestContext.Encode(token), NewPassword = "NewPass12" },
            default);

    private void IdentityReturns(Result result) =>
        _t.Identity.Setup(s => s.ResetPasswordAsync(AuthTestContext.UserId, "valid-token", "NewPass12"))
            .ReturnsAsync(result);

    [Fact]
    public async Task Handle_ShouldReturnFailure_WhenResetFails()
    {
        var token = _t.AddVerificationToken("valid-token", VerificationTokenType.PasswordReset);
        IdentityReturns(Error.Validation("Auth.ResetPasswordFailed", "Invalid token"));

        var result = await Reset("valid-token");

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.False(token.IsUsed);
    }

    [Fact]
    public async Task Handle_ShouldReturnSuccess_WhenPasswordResetOk()
    {
        var token = _t.AddVerificationToken("valid-token", VerificationTokenType.PasswordReset);
        IdentityReturns(Result.Success());

        var result = await Reset("valid-token");

        Assert.True(result.IsSuccess);
        Assert.True(token.IsUsed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_EndsAllSessions_OnlyWhenTheResetSucceeds(bool accepted)
    {
        _t.AddVerificationToken("valid-token", VerificationTokenType.PasswordReset);
        var mine = _t.AddRefreshToken("mine");
        var other = _t.AddRefreshToken("other-device");
        var someoneElse = _t.AddRefreshToken("someone-else", userId: "u2");
        IdentityReturns(accepted ? Result.Success() : Error.Validation("Auth.ResetPasswordFailed", "no"));

        await Reset("valid-token");

        Assert.Equal(accepted, mine.IsRevoked);
        Assert.Equal(accepted, other.IsRevoked);
        Assert.False(someoneElse.IsRevoked);
    }

    [Theory]
    [InlineData(false, -1, "Auth.TokenExpired")]
    [InlineData(true, 60, "Auth.TokenUsed")]
    public async Task Handle_Rejects_SpentTokens(bool used, int expiresInMinutes, string code)
    {
        _t.AddVerificationToken("valid-token", VerificationTokenType.PasswordReset, used, expiresInMinutes);

        var result = await Reset("valid-token");

        Assert.Equal(code, result.Error!.Code);
        _t.Identity.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Rejects_TextThatIsNotBase64Url()
    {
        var result = await new ResetPasswordCommandHandler(_t.Identity.Object, _t.Db, _t.Time).Handle(
            new ResetPasswordCommand { VerificationToken = "not base64!", NewPassword = "NewPass12" }, default);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }
}

public class ConfirmEmailCommandHandlerTests
{
    private readonly AuthTestContext _t = new();

    private ValueTask<Result> Confirm() =>
        new ConfirmEmailCommandHandler(_t.Identity.Object, _t.Db, _t.Time)
            .Handle(new ConfirmEmailCommand { VerificationToken = AuthTestContext.Encode("confirm") }, default);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_MarksTheTokenUsed_OnlyWhenIdentityAccepts(bool accepted)
    {
        var token = _t.AddVerificationToken("confirm", VerificationTokenType.EmailVerification);
        _t.Identity.Setup(s => s.ConfirmEmailAsync(AuthTestContext.UserId, "confirm"))
            .ReturnsAsync(accepted ? Result.Success() : Error.Validation("Auth.ConfirmEmailFailed", "no"));

        var result = await Confirm();

        Assert.Equal(accepted, result.IsSuccess);
        Assert.Equal(accepted, token.IsUsed);
    }

    [Fact]
    public async Task Handle_Rejects_AnExpiredToken()
    {
        _t.AddVerificationToken("confirm", VerificationTokenType.EmailVerification, expiresInMinutes: -1);

        Assert.Equal("Auth.TokenExpired", (await Confirm()).Error!.Code);
        _t.Identity.VerifyNoOtherCalls();
    }
}
