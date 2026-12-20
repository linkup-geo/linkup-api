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

    public static readonly Error PhotoTooLarge = Error.Validation(
        "Posts.PhotoTooLarge", $"Each image must be at most {PostConstants.MaxPhotoSizeBytes / (1024 * 1024)} MB");

    public static readonly Error InvalidImage = Error.Validation("Posts.InvalidImage", "One of the files is not a valid image");
}
