using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Common.Models;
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
        if (token.IsRevoked && !token.WasJustReplaced(now, RefreshTokens.RotationGracePeriod))
            return await RejectReusedAsync(token, now, ct);

        if (token.IsExpiredAt(now))
            return AuthErrors.InvalidRefreshToken;

        var user = await db.UserViews.FirstOrDefaultAsync(u => u.Id == token.UserId, ct);
        if (user is null)
            return AuthErrors.InvalidRefreshToken;

        // Replaced a moment ago, so the answer got lost on its way or another request was faster. Refusing would
        // log the user out for a dropped connection; after the grace period a replaced token counts as stolen.
        if (token.IsRevoked)
        {
            logger.LogInformation("Refresh token of user {UserId} was replaced moments ago; issuing another", user.Id);
            return await IssueAsync(user, ct);
        }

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
            return current.WasJustReplaced(now, RefreshTokens.RotationGracePeriod)
                ? await IssueAsync(user, ct)
                : await RejectReusedAsync(current, now, ct);
        }

        var pair = await IssueAsync(user, ct);
        await transaction.CommitAsync(ct);
        return pair;
    }

    private async Task<TokenPair> IssueAsync(UserView user, CancellationToken ct)
    {
        var refreshToken = RefreshTokens.Issue(db, tokens, jwt.Value, time, user.Id);
        await db.SaveChangesAsync(ct);
        return new TokenPair { AccessToken = tokens.GenerateAccessToken(user), RefreshToken = refreshToken };
    }

    private async Task<Error> RejectReusedAsync(Domain.Entities.RefreshToken token, DateTime now, CancellationToken ct)
    {
        // A revoked token coming back means someone kept a copy, so no session can be trusted.
        logger.LogWarning("Revoked refresh token reused; revoking all sessions of user {UserId}", token.UserId);
        await RefreshTokens.RevokeAllAsync(db, token.UserId, now, ct);
        await db.SaveChangesAsync(ct);
        return AuthErrors.InvalidRefreshToken;
    }
}
