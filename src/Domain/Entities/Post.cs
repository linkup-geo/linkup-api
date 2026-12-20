using Domain.Constants;
using NetTopologySuite.Geometries;

namespace Domain.Entities;

public class Post
{
    private readonly List<PostPhoto> _postPhotos = [];

    // For EF Core.
    private Post() { }

    public string Id { get; private set; } = Guid.NewGuid().ToString();
    public string AuthorId { get; private set; } = null!;
    public string Content { get; private set; } = null!;
    public Point? Location { get; private set; }
    public string? Address { get; private set; }
    public List<PostComment> PostComments { get; private set; } = [];
    public IReadOnlyList<PostPhoto> PostPhotos => _postPhotos;
    public List<PostReaction> PostReactions { get; private set; } = [];
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public static Post Create(string authorId, string content, Point? location, string? address, DateTime createdAt) =>
        new()
        {
            AuthorId = authorId,
            Content = content,
            Location = location,
            Address = address,
            CreatedAt = createdAt
        };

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
        _postPhotos.Count - removing + adding <= PostConstants.MaxPhotosPerPost;

    /// <summary>Adds the photos after the current ones; callers should check the limit first and report it.</summary>
    public void AddPhotos(IReadOnlyCollection<PostPhoto> photos)
    {
        if (!CanChangePhotos(photos.Count, 0))
            throw new InvalidOperationException($"A post cannot have more than {PostConstants.MaxPhotosPerPost} photos.");

        var position = _postPhotos.Count == 0 ? 0 : _postPhotos.Max(p => p.Position) + 1;
        foreach (var photo in photos)
            photo.Position = position++;

        _postPhotos.AddRange(photos);
    }

    public void RemovePhotos(IReadOnlyCollection<string> publicIds) =>
        _postPhotos.RemoveAll(p => publicIds.Contains(p.PublicId));
}
