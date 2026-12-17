using Application.Common.DTOs;
using Application.Common.Models;
using Application.Users.Queries.GetUsersByDisplayName;
using Riok.Mapperly.Abstractions;

namespace Infrastructure.Identity;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class UserMapper
{
    // Used both in memory and as an EF Core projection (Followers.Count becomes a COUNT subquery).
    [MapProperty(nameof(ApplicationUser.Followers) + ".Count", nameof(User.FollowersCount))]
    [MapProperty(nameof(ApplicationUser.Followings) + ".Count", nameof(User.FollowingCount))]
    [MapperIgnoreTarget(nameof(User.FollowerIds))]
    [MapperIgnoreTarget(nameof(User.FollowingIds))]
    public static partial User ToUser(this ApplicationUser user);

    public static partial IQueryable<User> ProjectToUser(this IQueryable<ApplicationUser> query);

    [MapperIgnoreTarget(nameof(SearchedUserDto.IsFollowed))]
    public static partial SearchedUserDto ToSearchedDto(this ApplicationUser user);

    [MapperIgnoreTarget(nameof(SearchedUserDto.IsFollowed))]
    public static partial SearchedUserDto ToSearchedDto(this User user);

    [MapProperty(nameof(ApplicationUser.EmailConfirmed), nameof(UserProfileDto.IsVerified))]
    [MapProperty(nameof(ApplicationUser.Followers) + ".Count", nameof(UserProfileDto.FollowersCount))]
    [MapProperty(nameof(ApplicationUser.Followings) + ".Count", nameof(UserProfileDto.FollowingCount))]
    [MapperIgnoreTarget(nameof(UserProfileDto.IsFollowing))]
    public static partial UserProfileDto ToProfileDto(this ApplicationUser user);

    [MapProperty(nameof(User.EmailConfirmed), nameof(UserProfileDto.IsVerified))]
    [MapperIgnoreTarget(nameof(UserProfileDto.IsFollowing))]
    public static partial UserProfileDto ToProfileDto(this User user);
}
