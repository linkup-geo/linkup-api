using Application.Common.Results;
using Application.Features.Posts;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Tests.Application.Features.Posts;

public class PostValidatorTests
{
    [Theory]
    [InlineData("", false)]
    [InlineData("hi", false)]
    [InlineData("This is valid content", true)]
    public void Create_ChecksContent(string content, bool valid) =>
        Assert.Equal(valid, new CreatePostValidator().Validate(new CreatePostCommand(content)).IsValid);

    [Fact]
    public void Create_RejectsContentOver300() =>
        Assert.False(new CreatePostValidator().Validate(new CreatePostCommand(new string('A', 301))).IsValid);

    [Theory]
    [InlineData(null, true)]
    [InlineData("", false)]
    [InlineData("1234", false)]
    public void Edit_ChecksContentWhenGiven(string? content, bool valid) =>
        Assert.Equal(valid, new EditPostValidator().Validate(new EditPostCommand("p1", content)).IsValid);

    [Theory]
    [InlineData(100, true)]
    [InlineData(301, false)]
    public void Edit_ChecksContentLength(int length, bool valid) =>
        Assert.Equal(valid, new EditPostValidator().Validate(new EditPostCommand("p1", new string('A', length))).IsValid);
}

public class CreatePostTests
{
    private static CreatePostHandler Handler(PostTestContext c) =>
        new(c.Db, c.CurrentUser.Object, c.Storage.Object, c.Validator.Object, c.Time,
            NullLogger<CreatePostHandler>.Instance);

    [Fact]
    public async Task SavesEveryFieldAndReturnsTheId()
    {
        var c = await PostTestContext.Create();

        var result = await Handler(c).Handle(
            new CreatePostCommand("Hello world!", 10, 20, "Somewhere", PostTestContext.Files("a")), default);

        Assert.True(result.IsSuccess);
        var post = await c.Db.Posts.Include(p => p.PostPhotos).SingleAsync();
        Assert.Equal(result.Value, post.Id);
        Assert.Equal("me", post.AuthorId);
        Assert.Equal("Hello world!", post.Content);
        Assert.Equal("Somewhere", post.Address);
        Assert.Equal(10, post.Location!.Y);
        Assert.Equal(20, post.Location.X);
        Assert.Equal(PostTestContext.Now, post.CreatedAt);
        Assert.Equal("a", Assert.Single(post.PostPhotos).PublicId);
    }

    [Fact]
    public async Task FailedUpload_SavesNothingAndRemovesTheEarlierUploads()
    {
        var c = await PostTestContext.Create();
        c.FailUpload("b");

        var result = await Handler(c).Handle(
            new CreatePostCommand("Test content", Photos: PostTestContext.Files("a", "b")), default);

        Assert.Equal("Images.UploadFailed", result.Error!.Code);
        Assert.Empty(c.Db.Posts);
        Assert.Equal(["a"], c.Deleted);
    }

    [Fact]
    public async Task ThrownUpload_RemovesTheEarlierUploads()
    {
        var c = await PostTestContext.Create();
        c.Storage
            .Setup(s => s.UploadAsync(It.IsAny<Stream>(), "b", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException());

        await Assert.ThrowsAsync<HttpRequestException>(async () => await Handler(c).Handle(
            new CreatePostCommand("Test content", Photos: PostTestContext.Files("a", "b")), default));

        Assert.Equal(["a"], c.Deleted);
    }

    [Fact]
    public async Task InvalidImage_UploadsNothing()
    {
        var c = await PostTestContext.Create();
        c.Validator.Setup(v => v.IsValidImage(It.IsAny<Stream>())).Returns(false);

        var result = await Handler(c).Handle(
            new CreatePostCommand("Test content", Photos: PostTestContext.Files("a")), default);

        Assert.Equal(PostErrors.InvalidImage, result.Error);
        c.Storage.Verify(
            s => s.UploadAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TooManyPhotos_IsRejected()
    {
        var c = await PostTestContext.Create();
        var files = PostTestContext.Files(Enumerable.Range(0, 11).Select(i => $"f{i}").ToArray());

        var result = await Handler(c).Handle(new CreatePostCommand("Test content", Photos: files), default);

        Assert.Equal(PostErrors.TooManyPhotos, result.Error);
    }
}

public class EditPostTests
{
    private static EditPostHandler Handler(PostTestContext c) =>
        new(c.Db, c.CurrentUser.Object, c.Storage.Object, c.Validator.Object, c.Time,
            NullLogger<EditPostHandler>.Instance);

    private static async Task<PostTestContext> WithPost(string author = "me", int photos = 2)
    {
        var c = await PostTestContext.Create();
        var post = new Post { Id = "p1", AuthorId = author, Content = "Original" };
        post.PostPhotos.AddRange(Enumerable.Range(0, photos)
            .Select(i => new PostPhoto { Url = $"u{i}", PublicId = $"old{i}" }));
        c.Db.Posts.Add(post);
        await c.Db.SaveChangesAsync();
        return c;
    }

    [Fact]
    public async Task UpdatesThePostAndSwapsPhotos()
    {
        var c = await WithPost();

        var result = await Handler(c).Handle(new EditPostCommand(
            "p1", "Updated content", PhotosToAdd: PostTestContext.Files("new"), PhotosToDelete: ["old0"]), default);

        Assert.True(result.IsSuccess);
        var post = await c.Db.Posts.Include(p => p.PostPhotos).SingleAsync();
        Assert.Equal("Updated content", post.Content);
        Assert.Equal(PostTestContext.Now, post.UpdatedAt);
        Assert.Equal(["new", "old1"], post.PostPhotos.Select(p => p.PublicId).Order());
        Assert.Equal(["old0"], c.Deleted);
    }

    [Fact]
    public async Task EditWithNoChanges_Succeeds()
    {
        var c = await WithPost();

        Assert.True((await Handler(c).Handle(new EditPostCommand("p1"), default)).IsSuccess);
    }

    [Fact]
    public async Task MissingPost_IsNotFound()
    {
        var c = await WithPost();

        var result = await Handler(c).Handle(new EditPostCommand("nope", "Updated content"), default);

        Assert.Equal(PostErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task SomeoneElsesPost_IsForbiddenAndUploadsNothing()
    {
        var c = await WithPost(author: "other");

        var result = await Handler(c).Handle(
            new EditPostCommand("p1", PhotosToAdd: PostTestContext.Files("new")), default);

        Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
        c.Storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PhotoOfAnotherPost_IsNotDeleted()
    {
        var c = await WithPost();

        var result = await Handler(c).Handle(new EditPostCommand("p1", PhotosToDelete: ["elsewhere"]), default);

        Assert.Equal(PostErrors.PhotoNotInPost, result.Error);
        c.Storage.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public async Task PhotoLimit_CountsRemovedPhotos(int removing, bool allowed)
    {
        var c = await WithPost(photos: 10);
        List<string> toDelete = removing == 0 ? [] : ["old0"];

        var result = await Handler(c).Handle(new EditPostCommand(
            "p1", PhotosToAdd: PostTestContext.Files("new"), PhotosToDelete: toDelete), default);

        Assert.Equal(allowed, result.IsSuccess);
    }

    [Fact]
    public async Task FailedUpload_KeepsTheOldPhotos()
    {
        var c = await WithPost();
        c.FailUpload("new");

        var result = await Handler(c).Handle(new EditPostCommand(
            "p1", PhotosToAdd: PostTestContext.Files("new"), PhotosToDelete: ["old0"]), default);

        Assert.True(result.IsFailure);
        Assert.Equal(2, await c.Db.PostPhotos.CountAsync());
        Assert.Empty(c.Deleted);
    }
}

public class DeletePostTests
{
    private static DeletePostHandler Handler(PostTestContext c) =>
        new(c.Db, c.CurrentUser.Object, c.Storage.Object, NullLogger<DeletePostHandler>.Instance);

    private static async Task<PostTestContext> WithPost(string author)
    {
        var c = await PostTestContext.Create();
        c.Db.Posts.Add(new Post
        {
            Id = "p1",
            AuthorId = author,
            Content = "c",
            PostPhotos = [new PostPhoto { Url = "u", PublicId = "img" }]
        });
        await c.Db.SaveChangesAsync();
        return c;
    }

    [Fact]
    public async Task DeletesTheRowAndItsImages_EvenWhenStorageFails()
    {
        var c = await WithPost("me");
        c.Storage
            .Setup(s => s.DeleteAsync("img", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException());

        var result = await Handler(c).Handle(new DeletePostCommand("p1"), default);

        Assert.True(result.IsSuccess);
        Assert.Empty(c.Db.Posts);
        c.Storage.Verify(s => s.DeleteAsync("img", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SomeoneElsesPost_IsForbidden()
    {
        var c = await WithPost("other");

        var result = await Handler(c).Handle(new DeletePostCommand("p1"), default);

        Assert.Equal(PostErrors.NotAuthor, result.Error);
        Assert.Single(c.Db.Posts);
        c.Storage.VerifyNoOtherCalls();
    }
}

public class TogglePostReactionTests
{
    [Fact]
    public async Task SetsTheStateIdempotently()
    {
        var c = await PostTestContext.Create();
        c.Db.Posts.Add(new Post { Id = "p1", AuthorId = "other", Content = "c" });
        await c.Db.SaveChangesAsync();
        var handler = new TogglePostReactionHandler(c.Db, c.CurrentUser.Object, c.Time);

        foreach (var liked in new[] { true, true })
            Assert.True((await handler.Handle(new TogglePostReactionCommand("p1", liked), default)).IsSuccess);
        Assert.Single(c.Db.PostReactions);

        foreach (var liked in new[] { false, false })
            Assert.True((await handler.Handle(new TogglePostReactionCommand("p1", liked), default)).IsSuccess);
        Assert.Empty(c.Db.PostReactions);

        var missing = await handler.Handle(new TogglePostReactionCommand("nope", true), default);
        Assert.Equal(PostErrors.NotFound, missing.Error);
    }
}
