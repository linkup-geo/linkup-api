namespace Domain.Common;

public abstract class BaseToken
{
    public int Id { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsExpiredAt(DateTime utcNow) => utcNow >= ExpiresAt;
}
