namespace Domain.Common;

public abstract class BaseToken
{
    public int Id { get; set; }
    public DateTime ExpiresAt { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    public bool IsExpiredAt(DateTime utcNow) => utcNow >= ExpiresAt;
}
