using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Common.Results;
using Application.Features.Users;
using Domain.Enums;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Application.Features.Auth;

public class ResendEmailVerificationCommand : IRequest<Result>;

public class ResendEmailVerificationCommandHandler(
    ICurrentUser currentUser,
    IIdentityService identity,
    IApplicationDbContext db,
    IEmailQueue emails,
    IOptions<JwtOptions> jwt,
    IOptions<ClientOptions> client,
    TimeProvider time)
    : IRequestHandler<ResendEmailVerificationCommand, Result>
{
    public async ValueTask<Result> Handle(ResendEmailVerificationCommand request, CancellationToken ct)
    {
        var userId = currentUser.Id;
        if (userId is null)
            return AuthErrors.Unauthorized;

        var user = await db.UserViews.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return UserErrors.NotFound;

        var remaining = await VerificationTokens.CooldownRemainingSecondsAsync(
            db, jwt.Value, time, userId, VerificationTokenType.EmailVerification, ct);
        if (remaining > 0)
            return AuthErrors.Cooldown(remaining);

        var token = await identity.GenerateEmailConfirmationTokenAsync(userId);
        await VerificationTokens.SaveAsync(
            db, jwt.Value, time, userId, VerificationTokenType.EmailVerification, token, ct);

        var email = VerificationTokens.ConfirmationEmail(client.Value, user.Email, token,
            "You recently requested to verify your email address. " +
            "Please click the button below to complete the verification process.",
            "Verify email address");
        emails.Enqueue(email with { Subject = "Confirm your email address" });

        return Result.Success();
    }
}
