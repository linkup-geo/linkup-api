using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.PostComments.Commands.CreatePostComment;
using Application.PostComments.Commands.DeletePostComment;
using Application.PostComments.Commands.TogglePostCommentReaction;
using Application.PostComments.Queries.GetPostComments;
using Application.Posts.Commands.CreatePost;
using Application.Posts.Commands.DeletePost;
using Application.Posts.Commands.EditPost;
using Application.Posts.Commands.TogglePostReaction;
using Application.Posts.Queries.GetHeatmapPoints;
using Application.Posts.Queries.GetPost;
using Application.Posts.Queries.GetPostClusters;
using Application.Posts.Queries.GetPosts;
using Application.Posts.Queries.GetUserPostRoutePoints;
using Domain.Constants;
using Domain.Enums;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Web.DTOs;
using Web.Infrastructure;
using Web.Infrastructure.Services;

namespace Web.Endpoints;

public class Posts : EndpointGroupBase
{
    public override void Map(WebApplication app)
    {
        app.MapGroup(this)
           .MapGet(GetPosts, "")
           .MapGet(GetHeatmapPoints, "heatmap-points")
           .MapGet(GetPostClusters, "clusters")
           .MapDelete(DeletePost, "{postId}")
           .MapDelete(DeletePostComment, "{postId}/comments/{commentId}")
           .MapGet(GetPost, "{postId}")
           .MapGet(GetUserPostLocations, "post-locations")
           .MapGet(GetPostComments, "{postId}/comments");

        app.MapGroup(this)
           .RequireAuthorization()
           .MapPost(CreatePost, "")
           .MapPatch(EditPost, "{postId}")
           .MapPost(TogglePostReaction, "{postId}/toggle-reaction")
           .MapPost(TogglePostCommentReaction, "{postId}/comments/{commentId}/toggle-reaction")
           .MapPost(CreatePostComment, "{postId}/comments");
    }

    public async Task<IResult> GetPosts(
        ISender sender,
        [FromQuery] double? latitude,
        [FromQuery] double? longitude,
        [FromQuery] string? cursor,
        [FromQuery] string? authorId,
        [FromQuery] string sort = "recent",
        [FromQuery] double radius = 10,
        [FromQuery] int pageSize = 10
        )
    {
        if (!Enum.TryParse<PostSortType>(sort, true, out var sortType))
            sortType = PostSortType.Recent;

        var query = new GetPostsQuery
        {
            Params = new PostParams
            {
                SortType = sortType,
                Latitude = latitude,
                Longitude = longitude,
                RadiusKm = radius,
                AuthorId = authorId
            },
            Cursor = cursor,
            PageSize = pageSize
        };
        var result = await sender.Send(query);
        return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
    }
    public async Task<IResult> GetPost(ISender sender, [FromRoute] string postId)
    {
        var result = await sender.Send(new GetPostQuery { PostId = postId });
        return result.IsSuccess ? Results.Ok(result.Value) : Results.NotFound(result.Error);
    }

    public async Task<IResult> TogglePostReaction(ISender sender, [FromRoute] string postId,
        [FromBody] TogglePostLikeRequest request)
    {
        var result = await sender.Send(new TogglePostReactionCommand
        {
            PostId = postId,
            IsLiked = request.IsLiked
        });

        return result.IsSuccess ? Results.Ok() : Results.BadRequest(result.Error);
    }

    public async Task<IResult> TogglePostCommentReaction(ISender sender, [FromRoute] string postId,
        [FromRoute] string commentId, [FromBody] TogglePostCommentLikeRequest request)
    {
        var result = await sender.Send(new TogglePostCommentReactionCommand
        {
            CommentId = commentId,
            IsLiked = request.IsLiked
        });

        return result.IsSuccess ? Results.Ok() : Results.BadRequest(result.Error);
    }

    public async Task<IResult> CreatePostComment(ISender sender, [FromRoute] string postId,
        [FromBody] CreatePostCommentRequest request)
    {
        var command = new CreatePostCommentCommand
        {
            PostId = postId,
            Content = request.Content,
            RepliedTo = request.RepliedTo
        };
        var result = await sender.Send(command);
        return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
    }

    public async Task<IResult> DeletePost(string postId, ISender sender)
    {
        var result = await sender.Send(new DeletePostCommand { PostId = postId });
        return result.IsSuccess ? Results.Ok() : Results.BadRequest(result.Error);
    }

    public async Task<IResult> DeletePostComment(string postId, string commentId, ISender sender)
    {
        var result = await sender.Send(new DeletePostCommentCommand { CommentId = commentId });
        return result.IsSuccess ? Results.Ok() : Results.BadRequest(result.Error);
    }

    public async Task<IResult> GetHeatmapPoints(
        ISender sender, [FromQuery] double minLat, [FromQuery] double minLon,
        [FromQuery] double maxLat, [FromQuery] double maxLon, [FromQuery] int zoom = 6)
    {
        var result = await sender.Send(new GetHeatmapPointsQuery
        {
            MinLat = minLat,
            MaxLat = maxLat,
            MinLon = minLon,
            MaxLon = maxLon,
            Zoom = zoom
        });

        return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
    }

    public async Task<IResult> GetPostClusters(ISender sender)
    {
        var result = await sender.Send(new GetPostClustersQuery());
        return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
    }

    public async Task<IResult> GetPostComments([FromRoute] string postId, ISender sender)
    {
        var result = await sender.Send(new GetPostCommentsQuery { PostId = postId });
        return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
    }

    public async Task<IResult> GetUserPostLocations([FromQuery] string userId, ISender sender)
    {
        var result = await sender.Send(new GetUserPostLocationsQuery { UserId = userId });
        return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
    }

    public async Task<IResult> CreatePost(
    [FromForm] CreatePostRequest request,
    ISender sender,
    IImageUploadService imageUploadService
    )
    {
        List<CloudinaryUploadDto> uploadedAssets;

        try
        {
            uploadedAssets = await imageUploadService.UploadAsync(
                request.PostPhotos,
                PostConstants.MaxPhotosPerPost
            );
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(ex.Message);
        }

        var command = new CreatePostCommand
        {
            Content = request.Content,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Address = request.Address,
            ImageRecords = uploadedAssets
        };

        var result = await sender.Send(command);
        return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error);
    }

    public async Task<IResult> EditPost(
    [FromForm] EditPostRequest request,
    [FromRoute] string postId,
    ISender sender,
    IPostService postService,
    IImageUploadService imageUploadService
    )
    {
        List<CloudinaryUploadDto> uploadedAssets;

        if (request.PhotosToAdd != null && request.PhotosToAdd.Count > 0)
        {
            var validationResult = await postService.ValidatePhotoLimitAsync(
                postId,
                request.PhotosToAdd.Count,
                request.PhotosToDelete,
                CancellationToken.None
            );

            if (!validationResult.IsSuccess)
                return Results.BadRequest(validationResult.Error);
        }

        try
        {
            uploadedAssets = await imageUploadService.UploadAsync(
                request.PhotosToAdd
            );
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(ex.Message);
        }

        var command = new EditPostCommand
        {
            PostId = postId,
            Content = request.Content,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Address = request.Address,
            PhotosToAdd = uploadedAssets,
            PhotosToDelete = request.PhotosToDelete
        };

        var result = await sender.Send(command);
        return result.IsSuccess ? Results.Ok() : Results.BadRequest(result.Error);
    }

}
