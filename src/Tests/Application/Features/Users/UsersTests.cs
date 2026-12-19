using Application.Common.Interfaces;
using Application.Common.Results;
using Application.Features.Geo;
using Application.Features.Users;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Tests.Application.Features.Users;

public class GetUserTests
{
    private readonly Mock<ICurrentUserService> _currentUser = new();

    [Fact]
    public async Task ReturnsCountsAndFollowState_WithoutEmail()
    {
        await using var db = TestDb.Create();
        db.Users.AddRange(TestDb.User("a", "Alice"), TestDb.User("b"), TestDb.User("c"));
        db.UserFollows.AddRange(UserFollow.Create("b", "a"), UserFollow.Create("c", "a"), UserFollow.Create("a", "c"));
        await db.SaveChangesAsync();
        _currentUser.Setup(c => c.Id).Returns("b");

        var result = await new GetUserHandler(db, _currentUser.Object).Handle(new GetUserQuery("a"), default);

        var profile = result.Value;
        Assert.Equal("Alice", profile.DisplayName);
        Assert.True(profile.IsVerified);
        Assert.Equal(2, profile.FollowersCount);
        Assert.Equal(1, profile.FollowingCount);
        Assert.True(profile.IsFollowing);
        Assert.DoesNotContain("email", System.Text.Json.JsonSerializer.Serialize(profile), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Anonymous_IsNotFollowing()
    {
        await using var db = TestDb.Create();
        db.Users.AddRange(TestDb.User("a"), TestDb.User("b"));
        db.UserFollows.Add(UserFollow.Create("b", "a"));
        await db.SaveChangesAsync();

        var result = await new GetUserHandler(db, _currentUser.Object).Handle(new GetUserQuery("a"), default);

        Assert.False(result.Value.IsFollowing);
    }

    [Fact]
    public async Task UnknownUser_IsNotFound()
    {
        await using var db = TestDb.Create();

        var result = await new GetUserHandler(db, _currentUser.Object).Handle(new GetUserQuery("nobody"), default);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }
}

public class ToggleFollowTests
{
    private readonly Mock<ICurrentUserService> _currentUser = new();

    private ToggleFollowHandler Handler(IApplicationDbContext db) => new(db, _currentUser.Object);

    private static async Task<global::Infrastructure.Persistence.ApplicationDbContext> TwoUsers()
    {
        var db = TestDb.Create();
        db.Users.AddRange(TestDb.User("me"), TestDb.User("other"));
        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task Follow_IsIdempotent()
    {
        await using var db = await TwoUsers();
        _currentUser.Setup(c => c.Id).Returns("me");

        for (var i = 0; i < 2; i++)
            Assert.True((await Handler(db).Handle(new ToggleFollowCommand("other", true), default)).IsSuccess);

        Assert.Equal(1, await db.UserFollows.CountAsync());
    }

    [Fact]
    public async Task Unfollow_RemovesTheFollow_AndIsIdempotent()
    {
        await using var db = await TwoUsers();
        db.UserFollows.Add(UserFollow.Create("me", "other"));
        await db.SaveChangesAsync();
        _currentUser.Setup(c => c.Id).Returns("me");

        for (var i = 0; i < 2; i++)
            Assert.True((await Handler(db).Handle(new ToggleFollowCommand("other", false), default)).IsSuccess);

        Assert.Equal(0, await db.UserFollows.CountAsync());
    }

    [Fact]
    public async Task FollowingYourself_IsAConflict()
    {
        await using var db = await TwoUsers();
        _currentUser.Setup(c => c.Id).Returns("me");

        var result = await Handler(db).Handle(new ToggleFollowCommand("me", true), default);

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal(0, await db.UserFollows.CountAsync());
    }

    [Fact]
    public async Task UnknownUser_IsNotFound()
    {
        await using var db = await TwoUsers();
        _currentUser.Setup(c => c.Id).Returns("me");

        var result = await Handler(db).Handle(new ToggleFollowCommand("nobody", true), default);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Anonymous_IsUnauthorized()
    {
        await using var db = await TwoUsers();

        var result = await Handler(db).Handle(new ToggleFollowCommand("other", true), default);

        Assert.Equal(ErrorType.Unauthorized, result.Error!.Type);
    }

    [Fact]
    public void UserFollow_RejectsSelfFollow() =>
        Assert.Throws<InvalidOperationException>(() => UserFollow.Create("a", "a"));
}

public class SearchUsersTests
{
    [Theory]
    [InlineData(10, null, true)]
    [InlineData(50, "0", true)]
    [InlineData(10, "20", true)]
    [InlineData(0, null, false)]
    [InlineData(51, null, false)]
    [InlineData(10, "abc", false)]
    [InlineData(10, "-1", false)]
    public void Validator_ChecksPageSizeAndCursor(int pageSize, string? cursor, bool valid) =>
        Assert.Equal(valid, new SearchUsersValidator().Validate(new SearchUsersQuery("x", cursor, pageSize)).IsValid);

    [Theory]
    [InlineData("plain", "plain")]
    [InlineData("100%", "100\\%")]
    [InlineData("a_b", "a\\_b")]
    [InlineData("a\\b", "a\\\\b")]
    [InlineData("%_\\", "\\%\\_\\\\")]
    public void EscapeLikePattern_MakesWildcardsLiteral(string input, string expected) =>
        Assert.Equal(expected, SearchUsersHandler.EscapeLikePattern(input));
}

public class GetRecommendedUsersTests
{
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IGeoQueries> _geo = new();

    private GetRecommendedUsersHandler Handler(IApplicationDbContext db) => new(db, _geo.Object, _currentUser.Object);

    [Fact]
    public async Task Anonymous_GetsTheMostFollowed_WithoutEmailOrAskingGeo()
    {
        await using var db = TestDb.Create();
        db.Users.AddRange(TestDb.User("a"), TestDb.User("b"), TestDb.User("c"));
        db.UserFollows.AddRange(UserFollow.Create("a", "c"), UserFollow.Create("b", "c"), UserFollow.Create("a", "b"));
        await db.SaveChangesAsync();

        var result = await Handler(db).Handle(new GetRecommendedUsersQuery(), default);

        Assert.Equal(["c", "b", "a"], result.Value.Select(r => r.User.Id));
        Assert.Equal(2, result.Value[0].FollowersCount);
        Assert.All(result.Value, r => Assert.Null(r.SameLocationsCount));
        _geo.Verify(g => g.GetNearbyAuthorsAsync(It.IsAny<string>(), It.IsAny<double>(), It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task NearbyAuthorsComeFirst_ThenMostFollowedExcludingSelfAndFollowed()
    {
        await using var db = TestDb.Create();
        db.Users.AddRange(TestDb.User("me"), TestDb.User("near"), TestDb.User("followed"), TestDb.User("popular"), TestDb.User("quiet"));
        db.UserFollows.AddRange(
            UserFollow.Create("me", "followed"), UserFollow.Create("near", "popular"), UserFollow.Create("quiet", "popular"));
        await db.SaveChangesAsync();
        _currentUser.Setup(c => c.Id).Returns("me");
        _geo.Setup(g => g.GetNearbyAuthorsAsync("me", It.IsAny<double>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new NearbyAuthor("near", 3)]);

        var result = (await Handler(db).Handle(new GetRecommendedUsersQuery(), default)).Value;

        Assert.Equal(["near", "popular", "quiet"], result.Select(r => r.User.Id));
        Assert.Equal(3, result[0].SameLocationsCount);
        Assert.Null(result[0].FollowersCount);
        Assert.Equal(2, result[1].FollowersCount);
    }
}
