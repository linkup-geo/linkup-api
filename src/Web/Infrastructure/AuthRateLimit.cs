using System.Threading.RateLimiting;
using Application.Common.Results;
using Microsoft.AspNetCore.RateLimiting;

namespace Web.Infrastructure;

public static class AuthRateLimit
{
    public const string Policy = "auth";

    /// <summary>A few attempts per minute for each client address on each endpoint it guards.</summary>
    public static IServiceCollection AddAuthRateLimiter(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(Policy, context => RateLimitPartition.GetFixedWindowLimiter(
                $"{context.Connection.RemoteIpAddress}|{context.GetEndpoint()?.DisplayName}",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));

            options.OnRejected = async (context, _) => await Result
                .Failure(Error.TooManyRequests("RateLimit.Exceeded", "Too many attempts. Please try again in a minute."))
                .ToHttpResult()
                .ExecuteAsync(context.HttpContext);
        });
}
