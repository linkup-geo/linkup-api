using Domain.Common;

namespace Domain.Entities;

public class RefreshToken : BaseToken
{
    /// <summary>SHA-256 of the token; the token itself is only ever held by the client.</summary>
    public string TokenHash { get; set; } = null!;
    public string UserId { get; set; } = null!;
    public DateTime? RevokedAt { get; private set; }
    public bool IsRevoked => RevokedAt != null;

    public bool IsActive(DateTime utcNow) => !IsRevoked && !IsExpiredAt(utcNow);

    public void Revoke(DateTime utcNow) => RevokedAt ??= utcNow;
}
