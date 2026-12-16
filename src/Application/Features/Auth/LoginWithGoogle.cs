using System.Security.Claims;
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Common.Results;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.Options;

namespace Application.Features.Auth;

/// <summary>Signs in with a Google principal and returns a refresh token.</summary>
public record LoginWithGoogleCommand(ClaimsPrincipal ClaimsPrincipal) : IRequest<Result<string>>;

public class LoginWithGoogleCommandValidator : AbstractValidator<LoginWithGoogleCommand>
{
    public LoginWithGoogleCommandValidator()
    {
        RuleFor(v => v.ClaimsPrincipal)
            .NotNull()
            .WithMessage("ClaimsPrincipal is required.");
    }
}

public class LoginWithGoogleCommandHandler(
    IIdentityService identity,
    ITokenService tokens,
    IApplicationDbContext db,
    IOptions<JwtOptions> jwt,
    TimeProvider time)
    : IRequestHandler<LoginWithGoogleCommand, Result<string>>
{
    private const string Provider = "Google";

    public async ValueTask<Result<string>> Handle(LoginWithGoogleCommand request, CancellationToken ct)
    {
        var principal = request.ClaimsPrincipal;
        var signIn = await identity.SignInExternalAsync(
            Provider,
            Claim(principal, ClaimTypes.NameIdentifier, "Provider key is null"),
            Claim(principal, ClaimTypes.Email, "Email is null"),
            principal.FindFirst(ClaimTypes.GivenName)?.Value ?? "Unknown");
        if (signIn.IsFailure)
            return signIn.Error!;

        var (userId, tookOver) = signIn.Value;

        // Whoever registered the account may still hold sessions; removing the password doesn't end them.
        if (tookOver)
            await RefreshTokens.RevokeAllAsync(db, userId, time.GetUtcNow().UtcDateTime, ct);

        var refreshToken = RefreshTokens.Issue(db, tokens, jwt.Value, time, userId);
        await db.SaveChangesAsync(ct);
        return refreshToken;
    }

    private static string Claim(ClaimsPrincipal principal, string type, string error) =>
        principal.FindFirst(type)?.Value ?? throw new ExternalLoginProviderException(Provider, error);
}
