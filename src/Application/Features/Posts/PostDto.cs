namespace Application.Features.Posts;

public sealed record PostAuthorDto(string Id, string DisplayName);

public sealed record PostPhotoDto(string Id, string Url, string PublicId, int? Width, int? Height);

public sealed record PostDto(
    string Id,
    string Content,
    double? Latitude,
    double? Longitude,
    string? Address,
    int ReactionCount,
    bool IsLikedByCurrentUser,
    int CommentCount,
    DateTime CreatedAt,
    List<PostPhotoDto> Photos,
    PostAuthorDto Author);
