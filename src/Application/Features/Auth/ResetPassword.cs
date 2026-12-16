using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Enums;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Auth;

public class ResetPasswordCommand : IRequest<Result>
{
    /// <summary>As carried by the emailed link (base64url).</summary>
    public string VerificationToken { get; set; } = null!;
    public string NewPassword { get; set; } = null!;
}

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(v => v.VerificationToken)
            .NotEmpty()
            .WithMessage("Verification token is required.");

        RuleFor(v => v.NewPassword).NewPassword();
    }
}

public class ResetPasswordCommandHandler(IIdentityService identity, IApplicationDbContext db, TimeProvider time)
    : IRequestHandler<ResetPasswordCommand, Result>
{
    public async ValueTask<Result> Handle(ResetPasswordCommand request, CancellationToken ct)
    {
        var value = VerificationTokens.Decode(request.VerificationToken);
        var token = await db.VerificationTokens.FirstOrDefaultAsync(
            t => t.Type == VerificationTokenType.PasswordReset && t.Token == value, ct);
        if (token is null)
            return AuthErrors.ResetPasswordFailed;

        if (token.IsUsed)
            return AuthErrors.TokenUsed;

        if (token.IsExpiredAt(time.GetUtcNow().UtcDateTime))
            return AuthErrors.TokenExpired;

        var result = await identity.ResetPasswordAsync(token.UserId, token.Token, request.NewPassword);
        if (result.IsFailure)
            return result.Error!;

        token.IsUsed = true;
        // Whoever knew the old password may still be signed in.
        await RefreshTokens.RevokeAllAsync(db, token.UserId, time.GetUtcNow().UtcDateTime, ct);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
