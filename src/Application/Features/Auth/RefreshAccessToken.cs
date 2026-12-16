using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Common.Results;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Features.Auth;

/// <summary>Exchanges a refresh token for a new access token and a new refresh token.</summary>
public record RefreshTokenCommand(string RefreshToken) : IRequest<Result<TokenPair>>;

public class RefreshTokenCommandHandler(
    ITokenService tokens,
    IApplicationDbContext db,
    IOptions<JwtOptions> jwt,
    TimeProvider time,
    ILogger<RefreshTokenCommandHandler> logger)
    : IRequestHandler<RefreshTokenCommand, Result<TokenPair>>
{
    public async ValueTask<Result<TokenPair>> Handle(RefreshTokenCommand request, CancellationToken ct)
    {
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        var token = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null)
            return AuthErrors.InvalidRefreshToken;

        var now = time.GetUtcNow().UtcDateTime;

        // A revoked token coming back means someone kept a copy, so no session of this user can be trusted.
        if (token.IsRevoked)
        {
            logger.LogWarning("Revoked refresh token reused; revoking all sessions of user {UserId}", token.UserId);
            await RefreshTokens.RevokeAllAsync(db, token.UserId, now, ct);
            await db.SaveChangesAsync(ct);
            return AuthErrors.InvalidRefreshToken;
        }

        if (!token.IsActive(now))
            return AuthErrors.InvalidRefreshToken;

        var user = await db.UserViews.FirstOrDefaultAsync(u => u.Id == token.UserId, ct);
        if (user is null)
            return AuthErrors.InvalidRefreshToken;

        token.Revoke(now);
        var replacement = RefreshTokens.Issue(db, tokens, jwt.Value, time, user.Id);
        await db.SaveChangesAsync(ct);

        return new TokenPair { AccessToken = tokens.GenerateAccessToken(user), RefreshToken = replacement };
    }
}
