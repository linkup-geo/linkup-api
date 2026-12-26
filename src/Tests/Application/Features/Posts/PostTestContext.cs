using Application.Common.Interfaces;
using Application.Features.Posts;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;
using Tests.Application.Features.Users;

namespace Tests.Application.Features.Posts;

/// <summary>Users "me" and "other", a fixed clock and mocked ports; image storage vouches for every upload.</summary>
internal sealed class PostTestContext
{
    public static readonly DateTime Now = new(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);

    private sealed class FakeTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    public TimeProvider Time { get; } = new FakeTime();
    public ApplicationDbContext Db { get; } = TestDb.Create();
    public Mock<ICurrentUser> CurrentUser { get; } = new();
    public Mock<IImageStorage> Storage { get; } = new();
    public List<string> Deleted { get; } = [];

    public static async Task<PostTestContext> Create(string? currentUser = "me")
    {
        var context = new PostTestContext();
        context.Db.Users.AddRange(TestDb.User("me", "Me"), TestDb.User("other", "Other"));
        await context.Db.SaveChangesAsync();

        context.CurrentUser.Setup(c => c.Id).Returns(currentUser);
        context.Storage
            .Setup(s => s.VerifyUpload(It.IsAny<UploadedImage>()))
            .Returns((UploadedImage image) => $"https://img/{image.PublicId}");
        context.Storage
            .Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string id, CancellationToken _) => context.Deleted.Add(id))
            .Returns(Task.CompletedTask);

        return context;
    }

    public void RefuseUpload(string publicId) =>
        Storage.Setup(s => s.VerifyUpload(It.Is<UploadedImage>(i => i.PublicId == publicId))).Returns((string?)null);

    public static List<UploadedPhoto> Photos(params string[] publicIds) =>
        publicIds.Select(id => new UploadedPhoto(id, 1, "signature", 800, 600)).ToList();
}
