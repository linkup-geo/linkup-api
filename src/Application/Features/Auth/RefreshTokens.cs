using Application.Common.Interfaces;
using Application.Common.Options;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Auth;

internal static class RefreshTokens
{
    /// <summary>How long a replaced token still works: for parallel requests and answers lost on the way.</summary>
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

    /// <summary>Stops the user's replaced tokens from working out their grace period. The caller saves.</summary>
    public static async Task EndGracePeriodsAsync(
        IApplicationDbContext db, string userId, DateTime now, CancellationToken ct)
    {
        var replaced = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.ReplacedAt >= now - RotationGracePeriod)
            .ToListAsync(ct);

        replaced.ForEach(t => t.Revoke(now));
    }

    /// <summary>Revokes every token of the user that still works. The caller saves.</summary>
    public static async Task RevokeAllAsync(IApplicationDbContext db, string userId, DateTime now, CancellationToken ct)
    {
        var usable = await db.RefreshTokens
            .Where(t => t.UserId == userId)
            .Where(t => t.RevokedAt == null || t.ReplacedAt >= now - RotationGracePeriod)
            .ToListAsync(ct);

        usable.ForEach(t => t.Revoke(now));
    }
}
