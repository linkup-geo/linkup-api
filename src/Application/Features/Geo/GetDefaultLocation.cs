using Application.Common.Interfaces;
using Application.Common.Results;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Geo;

public sealed record GetDefaultLocationQuery : IRequest<Result<LocationDto>>;

public sealed record LocationDto(double Latitude, double Longitude);

/// <summary>Picks the location of a random post that has photos, so the map opens somewhere interesting.</summary>
public sealed class GetDefaultLocationHandler(IApplicationDbContext db)
    : IRequestHandler<GetDefaultLocationQuery, Result<LocationDto>>
{
    public async ValueTask<Result<LocationDto>> Handle(GetDefaultLocationQuery request, CancellationToken ct)
    {
        var candidates = db.Posts.Where(p => p.Location != null && p.PostPhotos.Any());

        var total = await candidates.CountAsync(ct);
        if (total == 0)
            return Error.NotFound("Geo.NoDefaultLocation", "There are no posts with a location yet");

        var location = await candidates
            .OrderBy(p => p.Id)
            .Skip(Random.Shared.Next(total))
            .Select(p => p.Location)
            .FirstOrDefaultAsync(ct);

        return location is null
            ? Error.NotFound("Geo.NoDefaultLocation", "There are no posts with a location yet")
            : new LocationDto(location.Y, location.X);
    }
}
