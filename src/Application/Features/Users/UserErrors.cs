using Application.Common.Results;

namespace Application.Features.Users;

public static class UserErrors
{
    public static readonly Error NotFound = Error.NotFound("Users.NotFound", "User not found");
    public static readonly Error CannotFollowSelf = Error.Conflict("Users.CannotFollowSelf", "You can't follow yourself");
}
