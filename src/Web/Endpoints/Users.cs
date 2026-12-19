using Application.Features.Users;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Web.Contracts;
using Web.Infrastructure;

namespace Web.Endpoints;

public class Users : EndpointGroupBase
{
    public override void Map(WebApplication app)
    {
        app.MapGroup(this)
            .MapGet(GetUser, "{userId}")
            .MapGet(GetRecommendedUsers, "recommended")
            .MapGet(SearchUsers, "");

        app.MapGroup(this)
            .RequireAuthorization()
            .MapPost(ToggleFollow, "{followeeId}/toggle-follow");
    }

    public async Task<IResult> GetUser(ISender sender, string userId, CancellationToken ct) =>
        (await sender.Send(new GetUserQuery(userId), ct)).ToHttpResult();

    public async Task<IResult> ToggleFollow(
        ISender sender, [FromRoute] string followeeId, [FromBody] ToggleFollowRequest request, CancellationToken ct) =>
        (await sender.Send(new ToggleFollowCommand(followeeId, request.IsFollowed), ct)).ToHttpResult();

    public async Task<IResult> GetRecommendedUsers(ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetRecommendedUsersQuery(), ct)).ToHttpResult();

    public async Task<IResult> SearchUsers(
        ISender sender, [FromQuery] string displayName, CancellationToken ct,
        [FromQuery] string? cursor = null, [FromQuery] int pageSize = 10) =>
        (await sender.Send(new SearchUsersQuery(displayName, cursor, pageSize), ct)).ToHttpResult();
}
