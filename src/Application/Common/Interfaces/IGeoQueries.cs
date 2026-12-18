using Application.Features.Geo;

namespace Application.Common.Interfaces;

/// <summary>PostGIS aggregations that EF Core can't express in LINQ (raw SQL).</summary>
public interface IGeoQueries
{
    Task<List<HeatmapPointDto>> GetHeatmapPointsAsync(
        double minLon, double maxLon, double minLat, double maxLat, int zoom, CancellationToken ct);

    /// <summary>K-means clusters of all posts, without place names.</summary>
    Task<List<ClusterCenter>> GetClusterCentersAsync(CancellationToken ct);
}
