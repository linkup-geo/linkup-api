namespace Web.Contracts;

public sealed record CreateCommentRequest(string Content, string? RepliedTo);

public sealed record ToggleCommentReactionRequest(bool IsLiked);
