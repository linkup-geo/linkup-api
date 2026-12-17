using Application.Common;
using Application.Common.Interfaces;
using Mediator;

namespace Application.PostComments.Queries.GetPostComments;

public class GetPostCommentsQuery : IRequest<Result<List<PostCommentResponseDto>>>
{
    public string PostId { get; set; } = null!;
}

public class GetPostCommentsQueryHandler(ICommentService commentService)
    : IRequestHandler<GetPostCommentsQuery, Result<List<PostCommentResponseDto>>>
{
    public async ValueTask<Result<List<PostCommentResponseDto>>> Handle(GetPostCommentsQuery request, CancellationToken ct)
    {
        return await commentService.GetPostCommentsAsync(request.PostId);
    }
}
