using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Common.Results;
using Domain.Enums;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.Options;

namespace Application.Features.Auth;

public class ForgotPasswordCommand : IRequest<Result>
{
    public string Email { get; set; } = null!;
}

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Please enter a valid email address")
            .Must(email => email is null || email == email.Trim()).WithMessage("Please enter a valid email address");
    }
}

public class ForgotPasswordCommandHandler(
    IIdentityService identity,
    IApplicationDbContext db,
    IEmailQueue emails,
    IOptions<JwtOptions> jwt,
    IOptions<ClientOptions> client,
    TimeProvider time)
    : IRequestHandler<ForgotPasswordCommand, Result>
{
    public async ValueTask<Result> Handle(ForgotPasswordCommand request, CancellationToken ct)
    {
        // Success for unknown addresses too, so the endpoint doesn't tell who has an account.
        var userId = await identity.FindIdByEmailAsync(request.Email);
        if (userId is null)
            return Result.Success();

        var remaining = await VerificationTokens.CooldownRemainingSecondsAsync(
            db, jwt.Value, time, userId, VerificationTokenType.PasswordReset, ct);
        if (remaining > 0)
            return AuthErrors.Cooldown(remaining);

        var token = await identity.GeneratePasswordResetTokenAsync(userId);
        await VerificationTokens.SaveAsync(db, jwt.Value, time, userId, VerificationTokenType.PasswordReset, token, ct);

        emails.Enqueue(new EmailMessage(
            request.Email,
            "Password reset request",
            "Reset your password",
            "We received a request to reset your account password. Click the button below to choose a new password.",
            VerificationTokens.Link(client.Value, "reset-password", token),
            "Reset password",
            "If you did not request a password reset, please ignore this email. Your password will remain unchanged."));

        return Result.Success();
    }
}
