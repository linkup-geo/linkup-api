using System.Buffers.Text;
using System.Text;
using Application.Common.Interfaces;
using Application.Common.Options;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Auth;

/// <summary>The one-time tokens sent by email: stored as issued, carried in links as base64url.</summary>
internal static class VerificationTokens
{
    public static async Task<int> CooldownRemainingSecondsAsync(
        IApplicationDbContext db, JwtOptions jwt, TimeProvider time,
        string userId, VerificationTokenType type, CancellationToken ct)
    {
        var lastCreatedAt = await db.VerificationTokens
            .Where(t => t.UserId == userId && t.Type == type)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => (DateTime?)t.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (lastCreatedAt is null)
            return 0;

        var until = lastCreatedAt.Value.AddSeconds(jwt.VerificationToken.CooldownSeconds);
        return Math.Max(0, (int)(until - time.GetUtcNow().UtcDateTime).TotalSeconds);
    }

    public static async Task SaveAsync(
        IApplicationDbContext db, JwtOptions jwt, TimeProvider time,
        string userId, VerificationTokenType type, string token, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        db.VerificationTokens.Add(new VerificationToken
        {
            UserId = userId,
            Type = type,
            Token = token,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(jwt.VerificationToken.ExpireMinutes)
        });
        await db.SaveChangesAsync(ct);
    }

    public static string Link(ClientOptions client, string page, string token) =>
        $"{client.Url}/{page}?verificationToken={Base64Url.EncodeToString(Encoding.UTF8.GetBytes(token))}";

    /// <summary>The token carried by a link, or null when the text isn't base64url.</summary>
    public static string? Decode(string encoded) =>
        Base64Url.IsValid(encoded) ? Encoding.UTF8.GetString(Base64Url.DecodeFromChars(encoded)) : null;

    public static EmailMessage ConfirmationEmail(ClientOptions client, string to, string token, string message, string actionText) =>
        new(to, "Email verification", "Verify your email address", message,
            Link(client, "confirm-email", token), actionText);
}
