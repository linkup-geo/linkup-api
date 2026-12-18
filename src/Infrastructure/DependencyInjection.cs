using Application.Common.Interfaces;
using Application.Common.Options;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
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

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                o => o.UseNetTopologySuite()));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.AddIdentity<ApplicationUser, IdentityRole>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<ICookieService, CookieService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<ICloudinaryService, CloudinaryService>();
        services.AddScoped<IImageValidationService, ImageValidationService>();
        services.AddHttpClient<IGeocoder, LocationIqGeocoder>(client =>
        {
            client.BaseAddress = new Uri("https://us1.locationiq.com/v1/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<IGeoQueries, GeoQueries>();
        services.AddHostedService<ClusterRefreshService>();

        services.AddScoped<IPostService, PostService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IRecommendationsService, RecommendationsService>();
        services.AddScoped<IVerificationLinkService, VerificationLinkService>();

        services.AddScoped<IPostRepository, PostRepository>();
        services.AddScoped<IPostReactionRepository, PostReactionRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<ICommentReactionRepository, CommentReactionRepository>();
        services.AddScoped<IUserFollowRepository, UserFollowRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IVerificationTokenRepository, VerificationTokenRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        return services;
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
