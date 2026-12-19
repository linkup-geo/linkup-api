using Application.Features.Posts;

namespace Web.Contracts;

public sealed record PhotoUploadsRequest(int Count);

public sealed record CreatePostRequest(
    string Content, double? Latitude, double? Longitude, string? Address, List<UploadedPhoto>? Photos);

public sealed record EditPostRequest(
    string? Content, double? Latitude, double? Longitude, string? Address,
    List<UploadedPhoto>? PhotosToAdd, List<string>? PhotosToDelete);

public sealed record TogglePostReactionRequest(bool IsLiked);
