using Application.Features.Posts;

namespace Web.Infrastructure;

/// <summary>The uploaded files as the application sees them; disposing closes their streams.</summary>
public sealed class FormFiles(IFormFileCollection? files) : IDisposable
{
    public List<FileUpload> Uploads { get; } = (files ?? Enumerable.Empty<IFormFile>())
        .Where(f => f.Length > 0)
        .Select(f => new FileUpload(f.OpenReadStream(), f.FileName, f.ContentType))
        .ToList();

    public void Dispose() => Uploads.ForEach(u => u.Content.Dispose());
}
