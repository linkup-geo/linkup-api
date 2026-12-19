using Domain.Constants;
using NetTopologySuite.Geometries;

namespace Domain.Entities;

public class Post
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string AuthorId { get; set; } = null!;
    public string Content { get; set; } = null!;
    public Point? Location { get; set; }
    public string? Address { get; set; }
    public List<PostComment> PostComments { get; set; } = [];
    public List<PostPhoto> PostPhotos { get; set; } = [];
    public List<PostReaction> PostReactions { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public static Post Create(string authorId, string content, Point? location, string? address, DateTime createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(authorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        return new Post
        {
            AuthorId = authorId,
            Content = content,
            Location = location,
            Address = address,
            CreatedAt = createdAt
        };
    }

    /// <summary>Changes what is given; a null or blank value keeps the current one.</summary>
    public void Edit(string? content, Point? location, string? address, DateTime updatedAt)
    {
        if (!string.IsNullOrWhiteSpace(content))
            Content = content;

        if (!string.IsNullOrWhiteSpace(address))
            Address = address;

        Location = location ?? Location;
        UpdatedAt = updatedAt;
    }

    public bool CanChangePhotos(int adding, int removing) =>
        PostPhotos.Count - removing + adding <= PostConstants.MaxPhotosPerPost;

    /// <summary>Adds the photos, or none of them when the post would exceed the limit.</summary>
    public bool AddPhotos(IReadOnlyCollection<PostPhoto> photos)
    {
        if (!CanChangePhotos(photos.Count, 0))
            return false;

        var position = PostPhotos.Count == 0 ? 0 : PostPhotos.Max(p => p.Position) + 1;
        foreach (var photo in photos)
            photo.Position = position++;

        PostPhotos.AddRange(photos);
        return true;
    }

    public void RemovePhotos(IReadOnlyCollection<string> publicIds) =>
        PostPhotos.RemoveAll(p => publicIds.Contains(p.PublicId));
}
