using Application.Common.Interfaces;
using Application.Features.Geo;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

/// <summary>
/// Raw PostGIS SQL. Values are always interpolated into a <see cref="FormattableString"/>, so EF sends them as
/// parameters; the result rows are the (unmapped) Application records.
/// </summary>
public sealed class GeoQueries(ApplicationDbContext db) : IGeoQueries
{
    public async Task<List<HeatmapPointDto>> GetHeatmapPointsAsync(
        double minLon, double maxLon, double minLat, double maxLat, int zoom, CancellationToken ct)
    {
        double cellSize = zoom switch
        {
            <= 5 => 0.5,
            <= 8 => 0.2,
            <= 12 => 0.05,
            _ => 0.01
        };

        // From zoom 6 a cell is drawn at the average position of its posts; below that, at the grid node.
        return zoom >= 6
            ? await db.Database.SqlQuery<HeatmapPointDto>($"""
                SELECT AVG(ST_Y(p."Location"::geometry)) AS "Latitude",
                       AVG(ST_X(p."Location"::geometry)) AS "Longitude",
                       COUNT(*)::int AS "Count"
                FROM "Posts" p
                WHERE p."Location"::geometry && ST_MakeEnvelope({minLon}, {minLat}, {maxLon}, {maxLat}, 4326)
                GROUP BY ST_SnapToGrid(p."Location"::geometry, {cellSize}, {cellSize})
                """).ToListAsync(ct)
            // Group by the snapped column of a subquery: each interpolated value is a separate parameter,
            // so Postgres can't match a repeated expression in SELECT and GROUP BY.
            : await db.Database.SqlQuery<HeatmapPointDto>($"""
                SELECT ST_Y(cell.geom) AS "Latitude",
                       ST_X(cell.geom) AS "Longitude",
                       COUNT(*)::int AS "Count"
                FROM (
                    SELECT ST_SnapToGrid(p."Location"::geometry, {cellSize}, {cellSize}) AS geom
                    FROM "Posts" p
                    WHERE p."Location"::geometry && ST_MakeEnvelope({minLon}, {minLat}, {maxLon}, {maxLat}, 4326)
                ) cell
                GROUP BY cell.geom
                """).ToListAsync(ct);
    }

    public async Task<List<NearbyAuthor>> GetNearbyAuthorsAsync(
        string userId, double radiusMeters, int limit, CancellationToken ct) =>
        // ST_DWithin on geography takes meters and can use the GIST index on "Location".
        await db.Database.SqlQuery<NearbyAuthor>($"""
            SELECT p."AuthorId" AS "UserId", COUNT(*)::int AS "SameLocations"
            FROM "Posts" p
            WHERE p."AuthorId" <> {userId}
              AND p."Location" IS NOT NULL
              AND NOT EXISTS (
                  SELECT 1 FROM "UserFollows" f
                  WHERE f."FollowerId" = {userId} AND f."FolloweeId" = p."AuthorId")
              AND EXISTS (
                  SELECT 1 FROM "Posts" mine
                  WHERE mine."AuthorId" = {userId}
                    AND mine."Location" IS NOT NULL
                    AND ST_DWithin(mine."Location", p."Location", {radiusMeters}))
            GROUP BY p."AuthorId"
            ORDER BY COUNT(*) DESC, p."AuthorId"
            LIMIT {limit}
            """).ToListAsync(ct);

    public async Task<List<ClusterCenter>> GetClusterCentersAsync(CancellationToken ct)
    {
        var k = ClusterCache.ClusterCount;

        // LEAST: ST_ClusterKMeans fails when there are fewer posts than clusters.
        return await db.Database.SqlQuery<ClusterCenter>($"""
            WITH pts AS (
                SELECT ST_ClusterKMeans(
                           "Location"::geometry,
                           LEAST({k}, (SELECT COUNT(*)::int FROM "Posts" WHERE "Location" IS NOT NULL))
                       ) OVER () AS cluster_id,
                       "Location"::geometry AS geom
                FROM "Posts"
                WHERE "Location" IS NOT NULL
            ),
            cent AS (
                SELECT cluster_id, ST_Centroid(ST_Collect(geom)) AS centroid, COUNT(*)::int AS count
                FROM pts
                GROUP BY cluster_id
            ),
            med AS (
                SELECT DISTINCT ON (p.cluster_id) p.cluster_id, p.geom
                FROM pts p
                JOIN cent c ON p.cluster_id = c.cluster_id
                ORDER BY p.cluster_id, ST_Distance(p.geom, c.centroid)
            )
            SELECT c.cluster_id AS "Id",
                   ST_Y(m.geom) AS "Latitude",
                   ST_X(m.geom) AS "Longitude",
                   c.count AS "Count"
            FROM cent c
            JOIN med m ON c.cluster_id = m.cluster_id
            ORDER BY c.count DESC
            """).ToListAsync(ct);
    }
}
