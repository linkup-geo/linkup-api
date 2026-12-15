using Application.Common.Interfaces;
using Application.Common.Results;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Geo;

public sealed record GetUserPostLocationsQuery(string UserId) : IRequest<Result<List<PostLocationDto>>>;

public sealed record PostLocationDto(string PostId, double Latitude, double Longitude, DateTime CreatedAt);

public sealed class GetUserPostLocationsValidator : AbstractValidator<GetUserPostLocationsQuery>
{
    public GetUserPostLocationsValidator() => RuleFor(x => x.UserId).NotEmpty();
}

/// <summary>A user's posts with a location, oldest first, for drawing their route on the map.</summary>
public sealed class GetUserPostLocationsHandler(IApplicationDbContext db)
    : IRequestHandler<GetUserPostLocationsQuery, Result<List<PostLocationDto>>>
{
    public async ValueTask<Result<List<PostLocationDto>>> Handle(GetUserPostLocationsQuery request, CancellationToken ct)
    {
        var rows = await db.Posts
            .Where(p => p.AuthorId == request.UserId && p.Location != null)
            .OrderBy(p => p.CreatedAt)
            .Select(p => new { p.Id, p.Location, p.CreatedAt })
            .ToListAsync(ct);

        return rows.Select(r => new PostLocationDto(r.Id, r.Location!.Y, r.Location.X, r.CreatedAt)).ToList();
    }
}
