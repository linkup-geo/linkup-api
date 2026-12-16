using Domain.Common;

namespace Domain.Entities;

public class RefreshToken : BaseToken
{
    /// <summary>SHA-256 of the token; the token itself is only ever held by the client.</summary>
    public string TokenHash { get; set; } = null!;
    public string UserId { get; set; } = null!;
    public DateTime? RevokedAt { get; private set; }
    /// <summary>Set only when rotation replaced the token, not by logout or by ending all sessions.</summary>
    public DateTime? ReplacedAt { get; private set; }

    public bool IsRevoked => RevokedAt != null;

    public bool IsActive(DateTime utcNow) => !IsRevoked && !IsExpiredAt(utcNow);

    public void Revoke(DateTime utcNow) => RevokedAt ??= utcNow;

    /// <summary>Whether rotation replaced the token so recently that presenting it again is just a race.</summary>
    public bool WasJustReplaced(DateTime utcNow, TimeSpan grace) => ReplacedAt is { } at && utcNow - at <= grace;
}
