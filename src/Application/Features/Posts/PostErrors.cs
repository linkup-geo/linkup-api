using Application.Common.Results;
using Domain.Constants;

namespace Application.Features.Posts;

public static class PostErrors
{
    public static readonly Error NotFound = Error.NotFound("Posts.NotFound", "Post not found");
    public static readonly Error NotAuthor = Error.Forbidden("Posts.Forbidden", "You can only change your own posts");

    public static readonly Error TooManyPhotos = Error.Validation(
        "Posts.TooManyPhotos", $"You can't upload more than {PostConstants.MaxPhotosPerPost} photos");

    public static readonly Error PhotoNotInPost = Error.Validation(
        "Posts.PhotoNotInPost", "Invalid set of photos. Some photos were not found in the post");

    /// <summary>Not uploaded with a permit of ours, or already part of a post.</summary>
    public static readonly Error InvalidPhoto = Error.Validation(
        "Posts.InvalidPhoto", "One of the photos can't be used. Please add it again");
}
