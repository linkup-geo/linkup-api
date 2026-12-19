using Application.Common.Results;

namespace Application.Features.Comments;

public static class CommentErrors
{
    public static readonly Error NotFound = Error.NotFound("Comments.NotFound", "Comment not found");
    public static readonly Error PostNotFound = Error.NotFound("Comments.PostNotFound", "Post not found");
    public static readonly Error InvalidReply =
        Error.Validation("Comments.InvalidReply", "You can only reply to a comment on the same post");
    public static readonly Error NotAuthor = Error.Forbidden("Comments.Forbidden", "You can only delete your own comments");
}
