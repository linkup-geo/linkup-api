using Application.Common.Options;
using Application.Features.Posts;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Microsoft.Extensions.Options;

namespace Tests.Application.Features.Posts;

public class PostQueryTests
{
    // p1 is the newest; "old" is outside the 7 days of the top feed.
    private static async Task<PostTestContext> Feed(string? currentUser = "me")
    {
        var c = await PostTestContext.Create(currentUser);

        Post At(string id, string author, int daysAgo) =>
            new() { Id = id, AuthorId = author, Content = "c", CreatedAt = PostTestContext.Now.AddDays(-daysAgo) };

        c.Db.Posts.AddRange(At("p1", "me", 1), At("p2", "other", 2), At("p3", "other", 3), At("old", "other", 30));
        c.Db.PostReactions.AddRange(
            new PostReaction { PostId = "p3", UserId = "me" },
            new PostReaction { PostId = "p3", UserId = "other" },
            new PostReaction { PostId = "p2", UserId = "other" },
            new PostReaction { PostId = "old", UserId = "other" });
        c.Db.UserFollows.Add(UserFollow.Create("me", "other"));
        await c.Db.SaveChangesAsync();
        return c;
    }

    private static async Task<(string[] Ids, string? Next)> Get(PostTestContext c, GetPostsQuery query)
    {
        var handler = new GetPostsHandler(
            c.Db, c.CurrentUser.Object, c.Time, Options.Create(new PostOptions { TopPostsRangeDays = 7 }));
        var page = (await handler.Handle(query, default)).Value;
        return (page.Items.Select(p => p.Id).ToArray(), page.NextCursor);
    }

    [Fact]
    public async Task Recent_PagesByCursorUntilTheEnd()
    {
        var c = await Feed();

        var first = await Get(c, new GetPostsQuery(PageSize: 3));
        var second = await Get(c, new GetPostsQuery(PageSize: 3, Cursor: first.Next));

        Assert.Equal(["p1", "p2", "p3"], first.Ids);
        Assert.Equal(["old"], second.Ids);
        Assert.Null(second.Next);
    }

    [Fact]
    public async Task Recent_CanBeNarrowedToAnAuthor()
    {
        var c = await Feed();

        Assert.Equal(["p1"], (await Get(c, new GetPostsQuery(AuthorId: "me"))).Ids);
    }

    [Fact]
    public async Task Top_OrdersByLikesWithinTheRangeAndPagesByOffset()
    {
        var c = await Feed();

        var first = await Get(c, new GetPostsQuery(PostSortType.Top, PageSize: 2));
        var second = await Get(c, new GetPostsQuery(PostSortType.Top, PageSize: 2, Cursor: first.Next));

        Assert.Equal(["p3", "p2"], first.Ids);
        Assert.Equal("2", first.Next);
        Assert.Equal(["p1"], second.Ids);
        Assert.Null(second.Next);
    }

    [Fact]
    public async Task Following_ReturnsOnlyFollowedAuthors()
    {
        var c = await Feed();

        Assert.Equal(["p2", "p3", "old"], (await Get(c, new GetPostsQuery(PostSortType.Following))).Ids);
    }

    [Fact]
    public async Task Following_IsEmptyWhenAnonymous()
    {
        var c = await Feed(currentUser: null);

        Assert.Empty((await Get(c, new GetPostsQuery(PostSortType.Following))).Ids);
    }

    [Fact]
    public async Task GetPost_ReturnsCoordinatesPhotosAuthorAndCounts()
    {
        var c = await PostTestContext.Create();
        c.Db.Posts.Add(new Post
        {
            Id = "p1",
            AuthorId = "other",
            Content = "hello",
            Location = GeoPoint.From(50.4, 30.5),
            PostPhotos = [new PostPhoto { Url = "https://img/1", PublicId = "img" }]
        });
        c.Db.PostReactions.Add(new PostReaction { PostId = "p1", UserId = "me" });
        c.Db.PostComments.Add(PostComment.Create("p1", "me", "nice", null, PostTestContext.Now));
        await c.Db.SaveChangesAsync();

        var post = (await new GetPostHandler(c.Db, c.CurrentUser.Object).Handle(new GetPostQuery("p1"), default)).Value;

        Assert.Equal(50.4, post.Latitude);
        Assert.Equal(30.5, post.Longitude);
        Assert.Equal("img", Assert.Single(post.Photos).PublicId);
        Assert.Equal("Other", post.Author.DisplayName);
        Assert.Equal(1, post.ReactionCount);
        Assert.Equal(1, post.CommentCount);
        Assert.True(post.IsLikedByCurrentUser);
    }

    [Fact]
    public async Task GetPost_WithoutLocation_HasNullCoordinates_AndMissingIsNotFound()
    {
        var c = await Feed(currentUser: null);
        var handler = new GetPostHandler(c.Db, c.CurrentUser.Object);

        var post = (await handler.Handle(new GetPostQuery("p3"), default)).Value;

        Assert.Null(post.Latitude);
        Assert.Null(post.Longitude);
        Assert.False(post.IsLikedByCurrentUser);
        Assert.Equal(PostErrors.NotFound, (await handler.Handle(new GetPostQuery("nope"), default)).Error);
    }

    [Theory]
    [InlineData(null, 10, true)]
    [InlineData(12.0, 10, true)]
    [InlineData(0.0, 10, false)]
    [InlineData(-5.0, 10, false)]
    [InlineData(null, 0, false)]
    [InlineData(null, 51, false)]
    [InlineData(null, 50, true)]
    public void Validator_ChecksRadiusAndPageSize(double? radius, int pageSize, bool valid) =>
        Assert.Equal(valid, new GetPostsValidator().Validate(new GetPostsQuery(RadiusKm: radius, PageSize: pageSize)).IsValid);
}
