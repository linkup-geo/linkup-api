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
        authorized.MapPost("photo-uploads", RequestPhotoUploads).WithName(nameof(RequestPhotoUploads));
        authorized.MapPost("", CreatePost).WithName(nameof(CreatePost));
        authorized.MapPatch("{postId}", EditPost).WithName(nameof(EditPost));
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

    public async Task<IResult> RequestPhotoUploads(
        ISender sender, [FromBody] PhotoUploadsRequest request, CancellationToken ct) =>
        (await sender.Send(new RequestPhotoUploadsCommand(request.Count), ct)).ToHttpResult();

    public async Task<IResult> CreatePost(ISender sender, [FromBody] CreatePostRequest request, CancellationToken ct)
    {
        var command = new CreatePostCommand(
            request.Content, request.Latitude, request.Longitude, request.Address, request.Photos);
        return (await sender.Send(command, ct)).ToHttpResult();
    }

    public async Task<IResult> EditPost(
        ISender sender, [FromRoute] string postId, [FromBody] EditPostRequest request, CancellationToken ct)
    {
        var command = new EditPostCommand(
            postId, request.Content, request.Latitude, request.Longitude, request.Address,
            request.PhotosToAdd, request.PhotosToDelete);
        return (await sender.Send(command, ct)).ToHttpResult();
    }

    public async Task<IResult> DeletePost(ISender sender, [FromRoute] string postId, CancellationToken ct) =>
        (await sender.Send(new DeletePostCommand(postId), ct)).ToHttpResult();

    public async Task<IResult> TogglePostReaction(
        ISender sender, [FromRoute] string postId, [FromBody] TogglePostReactionRequest request, CancellationToken ct) =>
        (await sender.Send(new TogglePostReactionCommand(postId, request.IsLiked), ct)).ToHttpResult();
}
