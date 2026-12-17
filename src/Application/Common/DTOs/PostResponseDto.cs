
namespace Application.Common.DTOs;

public class PostResponseDto
{
    public string Id { get; set; } = null!;
    public string Content { get; set; } = null!;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Address { get; set; }
    public int ReactionCount { get; set; }
    public bool IsLikedByCurrentUser { get; set; }
    public int CommentCount { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<PostPhotoDto> Photos { get; set; } = new();

    public AuthorDto Author { get; set; } = null!;
}

public class PostPhotoDto
{
    public string Id { get; set; } = null!;
    public string Url { get; set; } = null!;
    public string PublicId { get; set; } = null!;
}
