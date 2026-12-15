using Application.Common;
using Application.Common.Interfaces;
using Mediator;

namespace Application.Geo.Queries.ReverseGeocode;

public class ReverseGeocodeQuery : IRequest<Result<string>>
{
    public double Lat { get; set; }
    public double Lon { get; set; }
}

public class ReverseGeocodeQueryHandler(ILocationIqService locationService)
    : IRequestHandler<ReverseGeocodeQuery, Result<string>>
{
    public async ValueTask<Result<string>> Handle(ReverseGeocodeQuery request, CancellationToken ct)
    {
        var result = await locationService.ReverseGeocodePlace(request.Lat, request.Lon);
        if (!result.IsSuccess || string.IsNullOrEmpty(result.Value))
            return Result<string>.Failure("Failed to reverse geocode");

        return Result<string>.Success(result.Value);
    }
}
