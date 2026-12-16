using Application.Common.Interfaces;
using Application.Common.Results;
using Domain.Enums;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Auth;

public class ConfirmEmailCommand : IRequest<Result>
{
    /// <summary>As carried by the emailed link (base64url).</summary>
    public string VerificationToken { get; set; } = null!;
}

public class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(v => v.VerificationToken)
            .NotEmpty()
            .WithMessage("Verification token is required.");
    }
}

public class ConfirmEmailCommandHandler(IIdentityService identity, IApplicationDbContext db, TimeProvider time)
    : IRequestHandler<ConfirmEmailCommand, Result>
{
    public async ValueTask<Result> Handle(ConfirmEmailCommand request, CancellationToken ct)
    {
        var value = VerificationTokens.Decode(request.VerificationToken);
        var token = await db.VerificationTokens.FirstOrDefaultAsync(
            t => t.Type == VerificationTokenType.EmailVerification && t.Token == value, ct);
        if (token is null)
            return AuthErrors.ConfirmEmailFailed;

        if (token.IsUsed)
            return AuthErrors.TokenUsed;

        if (token.IsExpiredAt(time.GetUtcNow().UtcDateTime))
            return AuthErrors.TokenExpired;

        var user = await db.UserViews.FirstOrDefaultAsync(u => u.Id == token.UserId, ct);
        if (user is null)
            return AuthErrors.ConfirmEmailFailed;

        if (user.EmailConfirmed)
            return AuthErrors.EmailAlreadyConfirmed;

        var result = await identity.ConfirmEmailAsync(user.Id, token.Token);
        if (result.IsFailure)
            return result.Error!;

        token.IsUsed = true;
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
