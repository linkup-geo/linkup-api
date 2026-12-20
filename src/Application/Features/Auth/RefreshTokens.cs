using Application.Common.Interfaces;
using Application.Common.Options;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Auth;

internal static class RefreshTokens
{
    /// <summary>How long a replaced token may come back (parallel requests, other tabs) without consequences.</summary>
    public static readonly TimeSpan RotationGracePeriod = TimeSpan.FromSeconds(30);

    /// <summary>Adds a new token for the user and returns its plain value. The caller saves.</summary>
    public static string Issue(
        IApplicationDbContext db, ITokenService tokens, JwtOptions jwt, TimeProvider time, string userId)
    {
        var token = tokens.GenerateRefreshToken();
        var now = time.GetUtcNow().UtcDateTime;

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = tokens.HashRefreshToken(token),
            CreatedAt = now,
            ExpiresAt = now.AddDays(jwt.RefreshToken.ExpireDays)
        });

        return token;
    }

    /// <summary>Revokes every live token of the user. The caller saves.</summary>
    public static async Task RevokeAllAsync(IApplicationDbContext db, string userId, DateTime now, CancellationToken ct)
    {
        var active = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(ct);

        active.ForEach(t => t.Revoke(now));
    }
}
