using Application.Features.Geo;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Web.Infrastructure;

namespace Web.Endpoints;

public class Geo : EndpointGroupBase
{
    public override void Map(WebApplication app)
    {
        app.MapGroup(this)
            .MapGet(ReverseGeocode, "reverse")
            .MapGet(GetDefaultLocation, "default");

        // The map data lives under /api/posts, which the frontend already uses.
        app.MapGroup("/api/posts").WithTags("Geo")
            .MapGet(GetHeatmapPoints, "heatmap-points")
            .MapGet(GetPostClusters, "clusters")
            .MapGet(GetUserPostLocations, "post-locations");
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
