using Application.Common.Interfaces;
using Application.Common.Results;
using FluentValidation;
using Mediator;

namespace Application.Features.Geo;

/// <summary>The name of the place at a point, or null when it has none (open sea) or the geocoder is down.</summary>
public sealed record ReverseGeocodeQuery(double Lat, double Lon) : IRequest<Result<string?>>;

public sealed class ReverseGeocodeValidator : AbstractValidator<ReverseGeocodeQuery>
{
    public ReverseGeocodeValidator()
    {
        RuleFor(x => x.Lat).InclusiveBetween(-90, 90);
        RuleFor(x => x.Lon).InclusiveBetween(-180, 180);
    }
}

public sealed class ReverseGeocodeHandler(IGeocoder geocoder) : IRequestHandler<ReverseGeocodeQuery, Result<string?>>
{
    public async ValueTask<Result<string?>> Handle(ReverseGeocodeQuery request, CancellationToken ct) =>
        await geocoder.ReverseGeocodeAsync(request.Lat, request.Lon, ct);
}
