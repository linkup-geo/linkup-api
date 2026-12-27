using Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Deletes old tokens at startup and then once a day: every refresh and every email with a link adds a row.
/// Revoked refresh tokens stay until they expire, because a revoked token coming back is how theft is noticed.
/// </summary>
public sealed class TokenCleanupService(
    IServiceScopeFactory scopeFactory,
    TimeProvider time,
    ILogger<TokenCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    /// <summary>Someone who opens an old email is still told that the link has expired or was used.</summary>
    private static readonly TimeSpan VerificationTokenRetention = TimeSpan.FromDays(30);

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
            var refresh = await db.RefreshTokens.Where(t => t.ExpiresAt <= now).ExecuteDeleteAsync(ct);

            var keepAfter = now - VerificationTokenRetention;
            var verification = await db.VerificationTokens.Where(t => t.ExpiresAt <= keepAfter).ExecuteDeleteAsync(ct);

            logger.LogInformation(
                "Deleted {RefreshCount} refresh tokens and {VerificationCount} verification tokens", refresh, verification);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Nothing depends on this, so the next run simply deletes more.
            logger.LogError(ex, "Deleting old tokens failed");
        }
    }
}
