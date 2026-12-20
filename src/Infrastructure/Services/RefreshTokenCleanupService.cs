using Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Deletes expired refresh tokens at startup and then once a day: every refresh adds a row. Revoked tokens stay
/// until they expire, because a revoked token coming back is how theft is noticed.
/// </summary>
public sealed class RefreshTokenCleanupService(
    IServiceScopeFactory scopeFactory,
    TimeProvider time,
    ILogger<RefreshTokenCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            do
            {
                await CleanUpAsync(stoppingToken);
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // shutting down
        }
    }

    private async Task CleanUpAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

            var now = time.GetUtcNow().UtcDateTime;
            var deleted = await db.RefreshTokens.Where(t => t.ExpiresAt <= now).ExecuteDeleteAsync(ct);

            logger.LogInformation("Deleted {Count} expired refresh tokens", deleted);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Nothing depends on this, so the next run simply deletes more.
            logger.LogError(ex, "Deleting expired refresh tokens failed");
        }
    }
}
