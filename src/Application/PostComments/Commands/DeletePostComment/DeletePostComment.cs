using Application.Common;
using Application.Common.Interfaces;
using Mediator;

namespace Application.PostComments.Commands.DeletePostComment;

public class DeletePostCommentCommand : IRequest<Result>
{
    public string CommentId { get; set; } = null!;
}

public class DeletePostCommentCommandHandler(ICommentService commentService) : IRequestHandler<DeletePostCommentCommand, Result>
{
    public async ValueTask<Result> Handle(DeletePostCommentCommand request, CancellationToken cancellationToken)
    {
        return await commentService.DeletePostCommentAsync(request.CommentId);
    }
}
