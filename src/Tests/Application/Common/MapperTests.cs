using Application.Common.Mapping;
using Domain.Entities;
using Infrastructure.Identity;
using NetTopologySuite.Geometries;

namespace Tests.Application.Common;

public class MapperTests
{
    [Fact]
    public void Post_MapsCoordinatesAndPhotos()
    {
        var post = new Post
        {
            AuthorId = "u1",
            Content = "hello",
            Location = new Point(30.5, 50.4),
            PostPhotos = [new PostPhoto { Url = "https://img/1", PublicId = "p1" }]
        };

        var dto = post.ToDto();

        Assert.Equal(post.Id, dto.Id);
        Assert.Equal(50.4, dto.Latitude);
        Assert.Equal(30.5, dto.Longitude);
        var photo = Assert.Single(dto.Photos);
        Assert.Equal("p1", photo.PublicId);
    }

    [Fact]
    public void Post_WithoutLocation_HasNullCoordinates()
    {
        var dto = new Post { AuthorId = "u1", Content = "x" }.ToDto();

        Assert.Null(dto.Latitude);
        Assert.Null(dto.Longitude);
    }

    [Fact]
    public void Comment_MapsReactionCountAndAuthorId()
    {
        var comment = new PostComment
        {
            AuthorId = "u2",
            PostId = "p",
            Content = "c",
            RepliedTo = "other",
            PostCommentReactions = [new PostCommentReaction(), new PostCommentReaction()]
        };

        var dto = comment.ToDto();

        Assert.Equal(2, dto.ReactionCount);
        Assert.Equal("u2", dto.Author.Id);
        Assert.Equal("other", dto.RepliedTo);
    }

    [Fact]
    public void ApplicationUser_MapsFollowerCountsAndVerification()
    {
        var user = new ApplicationUser
        {
            Id = "u1",
            UserName = "name",
            DisplayName = "Display",
            Email = "a@b.co",
            EmailConfirmed = true,
            Followers = [new UserFollow(), new UserFollow()],
            Followings = [new UserFollow()]
        };

        var model = user.ToUser();
        var profile = user.ToProfileDto();

        Assert.Equal(2, model.FollowersCount);
        Assert.Equal(1, model.FollowingCount);
        Assert.True(profile.IsVerified);
        Assert.Equal(2, profile.FollowersCount);
        Assert.Equal("Display", profile.DisplayName);
    }
}
