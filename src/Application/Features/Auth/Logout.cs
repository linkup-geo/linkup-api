using Application.Common.Interfaces;
using Application.Common.Results;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Auth;

/// <summary>Ends the session of a refresh token. Safe to repeat, and fine with an unknown token.</summary>
public record LogoutCommand(string RefreshToken) : IRequest<Result>;

public class LogoutCommandHandler(IApplicationDbContext db, ITokenService tokens, TimeProvider time)
    : IRequestHandler<LogoutCommand, Result>
{
    public async ValueTask<Result> Handle(LogoutCommand request, CancellationToken ct)
    {
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        var token = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (token is { IsRevoked: false })
        {
            var now = time.GetUtcNow().UtcDateTime;
            token.Revoke(now);
            // Otherwise the token this one has just replaced could bring the session back.
            await RefreshTokens.EndGracePeriodsAsync(db, token.UserId, now, ct);
            await db.SaveChangesAsync(ct);
        }

        return Result.Success();
    }
}
