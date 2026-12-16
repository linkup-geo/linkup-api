namespace Web.Contracts;

// Multipart forms. Classes with settable properties, as form binding needs.
public sealed class CreatePostRequest
{
    public string Content { get; set; } = null!;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Address { get; set; }
    public IFormFileCollection? PostPhotos { get; set; }
}

public sealed class EditPostRequest
{
    public string? Content { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Address { get; set; }
    public IFormFileCollection? PhotosToAdd { get; set; }
    public List<string>? PhotosToDelete { get; set; }
}

public sealed record TogglePostReactionRequest(bool IsLiked);
