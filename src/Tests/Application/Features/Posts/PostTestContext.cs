using Application.Common.Interfaces;
using Application.Common.Results;
using Application.Features.Posts;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;
using Tests.Application.Features.Users;

namespace Tests.Application.Features.Posts;

/// <summary>Users "me" and "other", a fixed clock and mocked ports; image storage accepts every upload.</summary>
internal sealed class PostTestContext
{
    public static readonly DateTime Now = new(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);

    private sealed class FakeTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    public TimeProvider Time { get; } = new FakeTime();
    public ApplicationDbContext Db { get; } = TestDb.Create();
    public Mock<ICurrentUserService> CurrentUser { get; } = new();
    public Mock<IImageStorage> Storage { get; } = new();
    public Mock<IImageValidator> Validator { get; } = new();
    public List<string> Deleted { get; } = [];

    public static async Task<PostTestContext> Create(string? currentUser = "me")
    {
        var context = new PostTestContext();
        context.Db.Users.AddRange(TestDb.User("me", "Me"), TestDb.User("other", "Other"));
        await context.Db.SaveChangesAsync();

        context.CurrentUser.Setup(c => c.Id).Returns(currentUser);
        context.Validator.Setup(v => v.IsValidImage(It.IsAny<Stream>())).Returns(true);
        context.Storage
            .Setup(s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Stream _, string name, CancellationToken _) =>
                Result.Success(new StoredImage($"https://img/{name}", name)));
        context.Storage
            .Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string id, CancellationToken _) => context.Deleted.Add(id))
            .Returns(Task.CompletedTask);

        return context;
    }

    public void FailUpload(string fileName) =>
        Storage
            .Setup(s => s.UploadAsync(It.IsAny<Stream>(), fileName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<StoredImage>(Error.Failure("Images.UploadFailed", "failed")));

    public static List<FileUpload> Files(params string[] names) =>
        names.Select(n => new FileUpload(new MemoryStream([1]), n, "image/png")).ToList();
}
