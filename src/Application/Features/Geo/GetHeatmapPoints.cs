using Application.Common.Interfaces;
using Application.Common.Results;
using Mediator;

namespace Application.Features.Geo;

public sealed record GetHeatmapPointsQuery(double MinLon, double MaxLon, double MinLat, double MaxLat, int Zoom)
    : IRequest<Result<List<HeatmapPointDto>>>;

public sealed record HeatmapPointDto(double Latitude, double Longitude, int Count);

public sealed class GetHeatmapPointsHandler(IGeoQueries geoQueries)
    : IRequestHandler<GetHeatmapPointsQuery, Result<List<HeatmapPointDto>>>
{
    public async ValueTask<Result<List<HeatmapPointDto>>> Handle(GetHeatmapPointsQuery request, CancellationToken ct) =>
        await geoQueries.GetHeatmapPointsAsync(
            request.MinLon, request.MaxLon, request.MinLat, request.MaxLat, request.Zoom, ct);
}
