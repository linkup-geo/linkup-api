using Application.Common;
using Application.Common.Interfaces;
using Mediator;

namespace Application.PostComments.Commands.TogglePostCommentReaction;

public class TogglePostCommentReactionCommand : IRequest<Result>
{
    public string CommentId { get; set; } = null!;
    public bool IsLiked { get; set; }
}

public class TogglePostCommentLikeRequest
{
    public bool IsLiked { get; set; }
}

public class TogglePostCommentReactionCommandHandler(ICommentService commentService, ICurrentUserService currentUserService)
    : IRequestHandler<TogglePostCommentReactionCommand, Result>
{
    public async ValueTask<Result> Handle(TogglePostCommentReactionCommand request, CancellationToken ct)
    {
        var userId = currentUserService.Id!;
        return await commentService.TogglePostCommentReactionAsync(request.CommentId, userId, request.IsLiked);
    }
}
