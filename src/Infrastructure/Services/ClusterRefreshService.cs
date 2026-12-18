using Application.Common.Interfaces;
using Application.Features.Geo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Services;

/// <summary>
/// Computes the post clusters, names them through the geocoder and publishes them to the cache, once at startup and then
/// every <see cref="ClusterCache.RefreshInterval"/>. Keeps the slow, rate-limited geocoding off the request path.
/// </summary>
public sealed class ClusterRefreshService(
    IServiceScopeFactory scopeFactory,
    IMemoryCache cache,
    ILogger<ClusterRefreshService> logger) : BackgroundService
{
    // LocationIQ's free tier allows about one request per second.
    private static readonly TimeSpan GeocodeDelay = TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(ClusterCache.RefreshInterval);
        try
        {
            do
            {
                await RefreshAsync(stoppingToken);
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // shutting down
        }
    }

    private async Task RefreshAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var geoQueries = scope.ServiceProvider.GetRequiredService<IGeoQueries>();
            var geocoder = scope.ServiceProvider.GetRequiredService<IGeocoder>();

            var centers = await geoQueries.GetClusterCentersAsync(ct);

            var clusters = new List<ClusterDto>(centers.Count);
            foreach (var center in centers)
            {
                var name = await geocoder.ReverseGeocodeAsync(center.Latitude, center.Longitude, ct);
                clusters.Add(new ClusterDto(center.Id, name ?? $"Cluster #{center.Id}", center.Latitude, center.Longitude, center.Count));
                await Task.Delay(GeocodeDelay, ct);
            }

            cache.Set(ClusterCache.Key, clusters);
            logger.LogInformation("Refreshed {Count} post clusters", clusters.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Keep serving the previous clusters and try again on the next tick.
            logger.LogError(ex, "Refreshing post clusters failed");
        }
    }
}
