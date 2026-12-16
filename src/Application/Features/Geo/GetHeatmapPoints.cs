using Application.Common.Interfaces;
using Application.Common.Results;
using FluentValidation;
using Mediator;

namespace Application.Features.Geo;

public sealed record GetHeatmapPointsQuery(double MinLon, double MaxLon, double MinLat, double MaxLat, int Zoom)
    : IRequest<Result<List<HeatmapPointDto>>>;

public sealed record HeatmapPointDto(double Latitude, double Longitude, int Count);

public sealed class GetHeatmapPointsValidator : AbstractValidator<GetHeatmapPointsQuery>
{
    public GetHeatmapPointsValidator()
    {
        RuleFor(x => x.MinLat).InclusiveBetween(-90, 90).LessThanOrEqualTo(x => x.MaxLat);
        RuleFor(x => x.MaxLat).InclusiveBetween(-90, 90);
        RuleFor(x => x.MinLon).InclusiveBetween(-180, 180).LessThanOrEqualTo(x => x.MaxLon);
        RuleFor(x => x.MaxLon).InclusiveBetween(-180, 180);
        RuleFor(x => x.Zoom).InclusiveBetween(0, 22);
    }
}

public sealed class GetHeatmapPointsHandler(IGeoQueries geoQueries)
    : IRequestHandler<GetHeatmapPointsQuery, Result<List<HeatmapPointDto>>>
{
    public async ValueTask<Result<List<HeatmapPointDto>>> Handle(GetHeatmapPointsQuery request, CancellationToken ct) =>
        await geoQueries.GetHeatmapPointsAsync(
            request.MinLon, request.MaxLon, request.MinLat, request.MaxLat, request.Zoom, ct);
}
