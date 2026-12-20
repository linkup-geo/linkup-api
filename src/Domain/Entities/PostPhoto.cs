namespace Domain.Entities;

public class PostPhoto
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string PostId { get; set; } = null!;
    public string Url { get; set; } = null!;
    public string PublicId { get; set; } = null!;
    /// <summary>In pixels; null for photos uploaded before sizes were kept.</summary>
    public int? Width { get; set; }
    public int? Height { get; set; }
    /// <summary>The place among the post's photos, in the order the author chose; set by the post.</summary>
    public int Position { get; internal set; }
    public Post Post { get; set; } = null!;
}
