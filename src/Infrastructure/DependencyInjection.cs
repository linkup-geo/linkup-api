using Application.Common.Interfaces;
using Application.Common.Options;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddValidatedOptions<JwtOptions>(JwtOptions.SectionName)
            .AddValidatedOptions<CloudinaryOptions>(CloudinaryOptions.SectionName)
            .AddValidatedOptions<SmtpOptions>(SmtpOptions.SectionName)
            .AddValidatedOptions<ClientOptions>(ClientOptions.SectionName)
            .AddValidatedOptions<LocationIqOptions>(LocationIqOptions.SectionName)
            .AddValidatedOptions<PostOptions>(PostOptions.SectionName);

        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddSingleton(TimeProvider.System);

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                o => o.UseNetTopologySuite()));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.AddIdentity<ApplicationUser, IdentityRole>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IImageStorage, CloudinaryImageStorage>();
        services.AddHttpClient<IGeocoder, LocationIqGeocoder>(client =>
        {
            client.BaseAddress = new Uri("https://us1.locationiq.com/v1/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<IGeoQueries, GeoQueries>();
        services.AddHostedService<ClusterRefreshService>();

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddHostedService<RefreshTokenCleanupService>();

        services.AddSingleton<EmailQueue>();
        services.AddSingleton<IEmailQueue>(sp => sp.GetRequiredService<EmailQueue>());
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddHostedService<EmailDispatcher>();

        return services;
    }

    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
    }

    private static IServiceCollection AddValidatedOptions<TOptions>(this IServiceCollection services, string section)
        where TOptions : class
    {
        services.AddOptions<TOptions>()
            .BindConfiguration(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        return services;
    }
}
