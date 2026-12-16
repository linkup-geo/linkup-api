using Application.Features.Posts;
using Domain.Enums;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Web.Contracts;
using Web.Infrastructure;

namespace Web.Endpoints;

public class Posts : EndpointGroupBase
{
    public override void Map(WebApplication app)
    {
        var posts = app.MapGroup("/api/posts").WithTags("Posts");
        posts.MapGet("", GetPosts).WithName(nameof(GetPosts));
        posts.MapGet("{postId}", GetPost).WithName(nameof(GetPost));

        var authorized = posts.MapGroup("").RequireAuthorization();
        // Form posts authenticate with a bearer token rather than a cookie, so antiforgery doesn't apply.
        authorized.MapPost("", CreatePost).WithName(nameof(CreatePost)).DisableAntiforgery();
        authorized.MapPatch("{postId}", EditPost).WithName(nameof(EditPost)).DisableAntiforgery();
        authorized.MapDelete("{postId}", DeletePost).WithName(nameof(DeletePost));
        authorized.MapPost("{postId}/toggle-reaction", TogglePostReaction).WithName(nameof(TogglePostReaction));
    }

    public async Task<IResult> GetPosts(
        ISender sender,
        CancellationToken ct,
        [FromQuery] double? latitude,
        [FromQuery] double? longitude,
        [FromQuery] string? cursor,
        [FromQuery] string? authorId,
        [FromQuery] string sort = "recent",
        [FromQuery] double radius = 10,
        [FromQuery] int pageSize = 10)
    {
        if (!Enum.TryParse<PostSortType>(sort, true, out var sortType))
            sortType = PostSortType.Recent;

        var query = new GetPostsQuery(sortType, latitude, longitude, radius, authorId, cursor, pageSize);
        return (await sender.Send(query, ct)).ToHttpResult();
    }

    public async Task<IResult> GetPost(ISender sender, [FromRoute] string postId, CancellationToken ct) =>
        (await sender.Send(new GetPostQuery(postId), ct)).ToHttpResult();

    public async Task<IResult> CreatePost(ISender sender, [FromForm] CreatePostRequest request, CancellationToken ct)
    {
        using var photos = new FormFiles(request.PostPhotos);
        var command = new CreatePostCommand(
            request.Content, request.Latitude, request.Longitude, request.Address, photos.Uploads);
        return (await sender.Send(command, ct)).ToHttpResult();
    }

    public async Task<IResult> EditPost(
        ISender sender, [FromRoute] string postId, [FromForm] EditPostRequest request, CancellationToken ct)
    {
        using var photos = new FormFiles(request.PhotosToAdd);
        var command = new EditPostCommand(
            postId, request.Content, request.Latitude, request.Longitude, request.Address,
            photos.Uploads, request.PhotosToDelete);
        return (await sender.Send(command, ct)).ToHttpResult();
    }

    public async Task<IResult> DeletePost(ISender sender, [FromRoute] string postId, CancellationToken ct) =>
        (await sender.Send(new DeletePostCommand(postId), ct)).ToHttpResult();

    public async Task<IResult> TogglePostReaction(
        ISender sender, [FromRoute] string postId, [FromBody] TogglePostReactionRequest request, CancellationToken ct) =>
        (await sender.Send(new TogglePostReactionCommand(postId, request.IsLiked), ct)).ToHttpResult();
}
