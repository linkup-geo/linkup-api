using Application.Common;
using Application.Common.DTOs;
using Application.Common.Interfaces;
using Mediator;

namespace Application.Geo.Queries.GetDefaultLocation;

public class GetDefaultLocationQuery : IRequest<Result<LocationDto>>
{
}

public class GetDefaultLocationQueryHandler(IGeoService geoService)
    : IRequestHandler<GetDefaultLocationQuery, Result<LocationDto>>
{
    public async ValueTask<Result<LocationDto>> Handle(GetDefaultLocationQuery request, CancellationToken ct)
    {
        return await geoService.GetDefaultLocation();
    }
}
