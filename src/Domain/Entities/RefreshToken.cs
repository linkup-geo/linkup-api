using Domain.Common;

namespace Domain.Entities;

public class RefreshToken : BaseToken
{
    /// <summary>SHA-256 of the token; the token itself is only ever held by the client.</summary>
    public string TokenHash { get; init; } = null!;
    public string UserId { get; init; } = null!;
    public DateTime? RevokedAt { get; private set; }
    /// <summary>Set when rotation replaced the token; cleared again when its session is ended on purpose.</summary>
    public DateTime? ReplacedAt { get; private set; }

    public bool IsRevoked => RevokedAt != null;

    public bool IsActive(DateTime utcNow) => !IsRevoked && !IsExpiredAt(utcNow);

    /// <summary>Ends the token for good: logging out must also stop a token that rotation has just replaced.</summary>
    public void Revoke(DateTime utcNow)
    {
        RevokedAt ??= utcNow;
        ReplacedAt = null;
    }

    /// <summary>Whether rotation replaced the token so recently that it may be used once more.</summary>
    public bool WasJustReplaced(DateTime utcNow, TimeSpan grace) => ReplacedAt is { } at && utcNow - at <= grace;
}
