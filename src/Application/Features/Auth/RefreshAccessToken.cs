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
        var token = await db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null)
            return AuthErrors.InvalidRefreshToken;

        var now = time.GetUtcNow().UtcDateTime;
        if (token.IsRevoked)
            return await RejectRevokedAsync(token, now, ct);

        if (!token.IsActive(now))
            return AuthErrors.InvalidRefreshToken;

        var user = await db.UserViews.FirstOrDefaultAsync(u => u.Id == token.UserId, ct);
        if (user is null)
            return AuthErrors.InvalidRefreshToken;

        // Revoking and issuing commit together, so a failure never leaves the user without a session.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Conditional on the token still being live: of two parallel requests only one gets to replace it.
        var rotated = await db.RefreshTokens
            .Where(t => t.Id == token.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.ReplacedAt, now), ct);

        if (rotated != 1)
        {
            await transaction.RollbackAsync(ct);
            var current = await db.RefreshTokens.AsNoTracking().FirstAsync(t => t.Id == token.Id, ct);
            return await RejectRevokedAsync(current, now, ct);
        }

        var replacement = RefreshTokens.Issue(db, tokens, jwt.Value, time, user.Id);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new TokenPair { AccessToken = tokens.GenerateAccessToken(user), RefreshToken = replacement };
    }

    private async Task<Error> RejectRevokedAsync(Domain.Entities.RefreshToken token, DateTime now, CancellationToken ct)
    {
        if (token.WasJustReplaced(now, RefreshTokens.RotationGracePeriod))
        {
            // The request that replaced it has already put the new cookie in the browser.
            logger.LogInformation("Refresh token of user {UserId} was replaced moments ago; rejected", token.UserId);
            return AuthErrors.InvalidRefreshToken;
        }

        // Otherwise a revoked token coming back means someone kept a copy, so no session can be trusted.
        logger.LogWarning("Revoked refresh token reused; revoking all sessions of user {UserId}", token.UserId);
        await RefreshTokens.RevokeAllAsync(db, token.UserId, now, ct);
        await db.SaveChangesAsync(ct);
        return AuthErrors.InvalidRefreshToken;
    }
}
