using Application.Features.Geo;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Web.Infrastructure;

namespace Web.Endpoints;

public class Geo : EndpointGroupBase
{
    public override void Map(WebApplication app)
    {
        var geo = app.MapGroup("/api/geo").WithTags("Geo");
        geo.MapGet("reverse", ReverseGeocode).WithName(nameof(ReverseGeocode));
        geo.MapGet("default", GetDefaultLocation).WithName(nameof(GetDefaultLocation));

        // The map data lives under /api/posts, which the frontend already uses.
        var posts = app.MapGroup("/api/posts").WithTags("Geo");
        posts.MapGet("heatmap-points", GetHeatmapPoints).WithName(nameof(GetHeatmapPoints));
        posts.MapGet("clusters", GetPostClusters).WithName(nameof(GetPostClusters));
        posts.MapGet("post-locations", GetUserPostLocations).WithName(nameof(GetUserPostLocations));
    }

    public async Task<IResult> ReverseGeocode(ISender sender, [FromQuery] double lat, [FromQuery] double lon,
        CancellationToken ct) =>
        (await sender.Send(new ReverseGeocodeQuery(lat, lon), ct)).ToHttpResult();

    public async Task<IResult> GetDefaultLocation(ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetDefaultLocationQuery(), ct)).ToHttpResult();

    public async Task<IResult> GetHeatmapPoints(
        ISender sender, [FromQuery] double minLat, [FromQuery] double minLon,
        [FromQuery] double maxLat, [FromQuery] double maxLon, CancellationToken ct, [FromQuery] int zoom = 6) =>
        (await sender.Send(new GetHeatmapPointsQuery(minLon, maxLon, minLat, maxLat, zoom), ct)).ToHttpResult();

    public async Task<IResult> GetPostClusters(ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetPostClustersQuery(), ct)).ToHttpResult();

    public async Task<IResult> GetUserPostLocations([FromQuery] string userId, ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetUserPostLocationsQuery(userId), ct)).ToHttpResult();
}
