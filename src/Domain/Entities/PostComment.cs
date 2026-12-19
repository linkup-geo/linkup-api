namespace Domain.Entities;

public class PostComment
{
    // For EF Core.
    private PostComment() { }

    public string Id { get; private set; } = Guid.NewGuid().ToString();
    public string Content { get; private set; } = null!;
    public string PostId { get; private set; } = null!;
    public string AuthorId { get; private set; } = null!;
    public Post Post { get; private set; } = null!;
    public string? RepliedTo { get; private set; }
    public List<PostCommentReaction> PostCommentReactions { get; private set; } = [];
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>A comment on a post, optionally a reply to another comment of the same post.</summary>
    public static PostComment Create(string postId, string authorId, string content, string? repliedTo, DateTime createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(postId);
        ArgumentException.ThrowIfNullOrWhiteSpace(authorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        return new PostComment
        {
            PostId = postId,
            AuthorId = authorId,
            Content = content,
            RepliedTo = repliedTo,
            CreatedAt = createdAt
        };
    }
}
