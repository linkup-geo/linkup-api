namespace Domain.Entities;

public class UserFollow
{
    // For EF Core.
    private UserFollow() { }

    public string FollowerId { get; private set; } = null!;
    public string FolloweeId { get; private set; } = null!;

    /// <summary>A user can't follow themselves; callers should check first and report it as a conflict.</summary>
    public static UserFollow Create(string followerId, string followeeId) =>
        followerId == followeeId
            ? throw new InvalidOperationException("A user cannot follow themselves.")
            : new UserFollow { FollowerId = followerId, FolloweeId = followeeId };
}
