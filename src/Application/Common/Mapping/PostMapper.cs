using Application.Common.DTOs;
using Application.PostComments.Queries.GetPostComments;
using Domain.Entities;
using Riok.Mapperly.Abstractions;

namespace Application.Common.Mapping;

/// <summary>
/// Entity → DTO mappings for posts and comments. Members that need other data
/// (author, counts, "liked by me") are filled in by the caller.
/// </summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class PostMapper
{
    [MapProperty(nameof(Post.PostPhotos), nameof(PostResponseDto.Photos))]
    [MapPropertyFromSource(nameof(PostResponseDto.Latitude), Use = nameof(GetLatitude))]
    [MapPropertyFromSource(nameof(PostResponseDto.Longitude), Use = nameof(GetLongitude))]
    [MapperIgnoreTarget(nameof(PostResponseDto.Author))]
    [MapperIgnoreTarget(nameof(PostResponseDto.ReactionCount))]
    [MapperIgnoreTarget(nameof(PostResponseDto.CommentCount))]
    [MapperIgnoreTarget(nameof(PostResponseDto.IsLikedByCurrentUser))]
    public static partial PostResponseDto ToDto(this Post post);

    public static partial PostPhotoDto ToDto(this PostPhoto photo);

    [MapProperty(nameof(PostComment.PostCommentReactions) + "." + nameof(List<PostCommentReaction>.Count),
        nameof(PostCommentResponseDto.ReactionCount))]
    [MapPropertyFromSource(nameof(PostCommentResponseDto.Author), Use = nameof(ToAuthor))]
    [MapperIgnoreTarget(nameof(PostCommentResponseDto.IsLikedByCurrentUser))]
    public static partial PostCommentResponseDto ToDto(this PostComment comment);

    private static double? GetLatitude(Post post) => post.Location?.Y;

    private static double? GetLongitude(Post post) => post.Location?.X;

    // DisplayName is filled in once the authors are loaded.
    private static AuthorDto ToAuthor(PostComment comment) => new() { Id = comment.AuthorId };
}
