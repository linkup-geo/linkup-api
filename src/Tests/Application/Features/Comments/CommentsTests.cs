using Application.Common.Interfaces;
using Application.Common.Results;
using Application.Features.Comments;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;
using Tests.Application.Features.Users;

namespace Tests.Application.Features.Comments;

internal static class CommentDb
{
    public static async Task<ApplicationDbContext> WithPost()
    {
        var db = TestDb.Create();
        db.Users.AddRange(TestDb.User("me", "Me"), TestDb.User("other", "Other"));
        db.Posts.AddRange(new Post { Id = "p1", AuthorId = "other", Content = "c" }, new Post { Id = "p2", AuthorId = "other", Content = "c" });
        await db.SaveChangesAsync();
        return db;
    }

    public static Mock<ICurrentUserService> As(string? id)
    {
        var m = new Mock<ICurrentUserService>();
        m.Setup(c => c.Id).Returns(id);
        return m;
    }
}

public class CreateCommentTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
    private readonly TimeProvider _time = new FakeTime(Now);

    private sealed class FakeTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private CreateCommentHandler Handler(IApplicationDbContext db, string? user = "me") =>
        new(db, CommentDb.As(user).Object, _time);

    [Theory]
    [InlineData("", false)]
    [InlineData("12", false)]
    [InlineData("123", true)]
    [InlineData("A", false)]
    public void Validator_ChecksMinimumLength(string content, bool valid) =>
        Assert.Equal(valid, new CreateCommentValidator().Validate(new CreateCommentCommand("p1", content, null)).IsValid);

    [Fact]
    public void Validator_RejectsContentOver300() =>
        Assert.False(new CreateCommentValidator().Validate(new CreateCommentCommand("p1", new string('A', 301), null)).IsValid);

    [Fact]
    public void Validator_AcceptsContentOf100() =>
        Assert.True(new CreateCommentValidator().Validate(new CreateCommentCommand("p1", new string('A', 100), null)).IsValid);

    [Fact]
    public async Task Creates_AndReturnsTheCommentId_NotThePostId()
    {
        await using var db = await CommentDb.WithPost();

        var result = await Handler(db).Handle(new CreateCommentCommand("p1", "hello", null), default);

        var comment = await db.PostComments.SingleAsync();
        Assert.Equal(comment.Id, result.Value);
        Assert.NotEqual("p1", result.Value);
        Assert.Equal(("p1", "me", "hello"), (comment.PostId, comment.AuthorId, comment.Content));
        Assert.Equal(Now.UtcDateTime, comment.CreatedAt);
    }

    [Fact]
    public async Task Reply_IsPersisted()
    {
        await using var db = await CommentDb.WithPost();
        var parent = (await Handler(db, "other").Handle(new CreateCommentCommand("p1", "first", null), default)).Value;

        await Handler(db).Handle(new CreateCommentCommand("p1", "answer", parent), default);

        Assert.Equal(parent, (await db.PostComments.SingleAsync(c => c.Content == "answer")).RepliedTo);
    }

    [Fact]
    public async Task Reply_ToACommentOnAnotherPost_IsRejected()
    {
        await using var db = await CommentDb.WithPost();
        var parent = (await Handler(db, "other").Handle(new CreateCommentCommand("p2", "first", null), default)).Value;

        var result = await Handler(db).Handle(new CreateCommentCommand("p1", "answer", parent), default);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(1, await db.PostComments.CountAsync());
    }

    [Fact]
    public async Task Reply_ToAMissingComment_IsRejected()
    {
        await using var db = await CommentDb.WithPost();

        var result = await Handler(db).Handle(new CreateCommentCommand("p1", "answer", "nope"), default);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public async Task MissingPost_IsNotFound()
    {
        await using var db = await CommentDb.WithPost();

        var result = await Handler(db).Handle(new CreateCommentCommand("nope", "hello", null), default);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Anonymous_IsUnauthorized()
    {
        await using var db = await CommentDb.WithPost();

        var result = await Handler(db, null).Handle(new CreateCommentCommand("p1", "hello", null), default);

        Assert.Equal(ErrorType.Unauthorized, result.Error!.Type);
    }
}

public class DeleteCommentTests
{
    private static async Task<(ApplicationDbContext Db, string CommentId)> WithComment()
    {
        var db = await CommentDb.WithPost();
        var comment = PostComment.Create("p1", "me", "hello", null, DateTime.UtcNow);
        db.PostComments.Add(comment);
        await db.SaveChangesAsync();
        return (db, comment.Id);
    }

    [Fact]
    public async Task Author_CanDelete()
    {
        var (db, id) = await WithComment();
        await using var _ = db;

        var result = await new DeleteCommentHandler(db, CommentDb.As("me").Object).Handle(new DeleteCommentCommand("p1", id), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, await db.PostComments.CountAsync());
    }

    [Fact]
    public async Task SomeoneElse_IsForbidden()
    {
        var (db, id) = await WithComment();
        await using var _ = db;

        var result = await new DeleteCommentHandler(db, CommentDb.As("other").Object).Handle(new DeleteCommentCommand("p1", id), default);

        Assert.Equal(ErrorType.Forbidden, result.Error!.Type);
        Assert.Equal(1, await db.PostComments.CountAsync());
    }

    [Theory]
    [InlineData("p1", "nope")]
    [InlineData("p2", null)] // right comment, wrong post
    public async Task MissingComment_IsNotFound(string postId, string? commentId)
    {
        var (db, id) = await WithComment();
        await using var _ = db;

        var result = await new DeleteCommentHandler(db, CommentDb.As("me").Object)
            .Handle(new DeleteCommentCommand(postId, commentId ?? id), default);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }
}

public class ToggleCommentReactionTests
{
    private static async Task<(ApplicationDbContext Db, string CommentId)> WithComment()
    {
        var db = await CommentDb.WithPost();
        var comment = PostComment.Create("p1", "other", "hello", null, DateTime.UtcNow);
        db.PostComments.Add(comment);
        await db.SaveChangesAsync();
        return (db, comment.Id);
    }

    private static ToggleCommentReactionHandler Handler(IApplicationDbContext db, string? user = "me") =>
        new(db, CommentDb.As(user).Object, TimeProvider.System);

    [Fact]
    public async Task Like_AndUnlike_AreIdempotent()
    {
        var (db, id) = await WithComment();
        await using var _ = db;

        for (var i = 0; i < 2; i++) Assert.True((await Handler(db).Handle(new ToggleCommentReactionCommand(id, true), default)).IsSuccess);
        Assert.Equal(1, await db.PostCommentReactions.CountAsync());

        for (var i = 0; i < 2; i++) Assert.True((await Handler(db).Handle(new ToggleCommentReactionCommand(id, false), default)).IsSuccess);
        Assert.Equal(0, await db.PostCommentReactions.CountAsync());
    }

    [Fact]
    public async Task MissingComment_IsNotFound()
    {
        var (db, _) = await WithComment();
        await using var _db = db;

        var result = await Handler(db).Handle(new ToggleCommentReactionCommand("nope", true), default);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Anonymous_IsUnauthorized()
    {
        var (db, id) = await WithComment();
        await using var _ = db;

        var result = await Handler(db, null).Handle(new ToggleCommentReactionCommand(id, true), default);

        Assert.Equal(ErrorType.Unauthorized, result.Error!.Type);
    }
}

public class GetCommentsTests
{
    [Fact]
    public async Task ReturnsNewestFirst_WithAuthorLikesAndMyLike()
    {
        await using var db = await CommentDb.WithPost();
        var older = PostComment.Create("p1", "other", "older", null, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var newer = PostComment.Create("p1", "me", "newer", older.Id, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        var elsewhere = PostComment.Create("p2", "me", "other post", null, DateTime.UtcNow);
        db.PostComments.AddRange(older, newer, elsewhere);
        db.PostCommentReactions.AddRange(
            new PostCommentReaction { PostCommentId = older.Id, UserId = "me" },
            new PostCommentReaction { PostCommentId = older.Id, UserId = "other" });
        await db.SaveChangesAsync();

        var result = await new GetCommentsHandler(db, CommentDb.As("me").Object).Handle(new GetCommentsQuery("p1"), default);

        var comments = result.Value;
        Assert.Equal(["newer", "older"], comments.Select(c => c.Content));
        Assert.Equal(older.Id, comments[0].RepliedTo);
        Assert.Equal(("me", "Me"), (comments[0].Author.Id, comments[0].Author.DisplayName));
        Assert.Equal((2, true), (comments[1].ReactionCount, comments[1].IsLikedByCurrentUser));
        Assert.Equal((0, false), (comments[0].ReactionCount, comments[0].IsLikedByCurrentUser));
    }

    [Fact]
    public async Task Anonymous_HasNoLikedComments()
    {
        await using var db = await CommentDb.WithPost();
        var c = PostComment.Create("p1", "other", "hello", null, DateTime.UtcNow);
        db.PostComments.Add(c);
        db.PostCommentReactions.Add(new PostCommentReaction { PostCommentId = c.Id, UserId = "me" });
        await db.SaveChangesAsync();

        var result = await new GetCommentsHandler(db, CommentDb.As(null).Object).Handle(new GetCommentsQuery("p1"), default);

        Assert.False(result.Value.Single().IsLikedByCurrentUser);
        Assert.Equal(1, result.Value.Single().ReactionCount);
    }

    [Fact]
    public async Task PostWithoutComments_IsEmpty()
    {
        await using var db = await CommentDb.WithPost();

        var result = await new GetCommentsHandler(db, CommentDb.As(null).Object).Handle(new GetCommentsQuery("p1"), default);

        Assert.Empty(result.Value);
    }
}
