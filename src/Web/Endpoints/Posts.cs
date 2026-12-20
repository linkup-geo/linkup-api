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
        app.MapGroup("/api/posts").WithTags("Posts")
            .MapGet(GetPosts, "")
            .MapGet(GetPost, "{postId}");

        app.MapGroup("/api/posts").WithTags("Posts")
            .RequireAuthorization()
            .MapPost(CreatePost, "")
            .MapPatch(EditPost, "{postId}")
            .MapDelete(DeletePost, "{postId}")
            .MapPost(TogglePostReaction, "{postId}/toggle-reaction");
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
