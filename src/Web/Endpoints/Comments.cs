using Application.Features.Comments;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Web.Contracts;
using Web.Infrastructure;

namespace Web.Endpoints;

public class Comments : EndpointGroupBase
{
    public override void Map(WebApplication app)
    {
        // Comments live under /api/posts, which the frontend already uses.
        var posts = app.MapGroup("/api/posts").WithTags("Comments");
        posts.MapGet("{postId}/comments", GetComments).WithName(nameof(GetComments));

        var authorized = posts.MapGroup("").RequireAuthorization();
        authorized.MapPost("{postId}/comments", CreateComment).WithName(nameof(CreateComment));
        authorized.MapDelete("{postId}/comments/{commentId}", DeleteComment).WithName(nameof(DeleteComment));
        authorized.MapPost("{postId}/comments/{commentId}/toggle-reaction", ToggleCommentReaction).WithName(nameof(ToggleCommentReaction));
    }

    public async Task<IResult> GetComments([FromRoute] string postId, ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetCommentsQuery(postId), ct)).ToHttpResult();

    public async Task<IResult> CreateComment(
        ISender sender, [FromRoute] string postId, [FromBody] CreateCommentRequest request, CancellationToken ct) =>
        (await sender.Send(new CreateCommentCommand(postId, request.Content, request.RepliedTo), ct)).ToHttpResult();

    public async Task<IResult> DeleteComment(
        ISender sender, [FromRoute] string postId, [FromRoute] string commentId, CancellationToken ct) =>
        (await sender.Send(new DeleteCommentCommand(postId, commentId), ct)).ToHttpResult();

    public async Task<IResult> ToggleCommentReaction(
        ISender sender, [FromRoute] string postId, [FromRoute] string commentId,
        [FromBody] ToggleCommentReactionRequest request, CancellationToken ct) =>
        (await sender.Send(new ToggleCommentReactionCommand(commentId, request.IsLiked), ct)).ToHttpResult();
}
