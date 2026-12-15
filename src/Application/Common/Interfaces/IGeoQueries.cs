using Application.Features.Geo;

namespace Application.Common.Interfaces;

/// <summary>PostGIS aggregations that EF Core can't express in LINQ (raw SQL).</summary>
public interface IGeoQueries
{
    Task<List<HeatmapPointDto>> GetHeatmapPointsAsync(
        double minLon, double maxLon, double minLat, double maxLat, int zoom, CancellationToken ct);

    /// <summary>K-means clusters of all posts, without place names.</summary>
    Task<List<ClusterCenter>> GetClusterCentersAsync(CancellationToken ct);

    /// <summary>
    /// Other users' authors, not yet followed by <paramref name="userId"/>, whose posts are within
    /// <paramref name="radiusMeters"/> of any post of <paramref name="userId"/>, most posts first.
    /// </summary>
    Task<List<NearbyAuthor>> GetNearbyAuthorsAsync(string userId, double radiusMeters, int limit, CancellationToken ct);
}
