using Application.Common.DTOs;
using Application.Common.Options;
using Application.Common.Results;
using Application.Features.Auth;
using Domain.Entities;
using Infrastructure.Persistence;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;
using Tests.Application.Features.Users;

namespace Tests.Application.Features.Auth;

/// <summary>Skipped unless LINKUP_TEST_DB holds the connection string of a PostGIS server.</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public const string Variable = "LINKUP_TEST_DB";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(Variable)))
            Skip = $"Set {Variable} to run against PostgreSQL.";
    }
}

/// <summary>Rotation relies on a conditional update in a transaction, which InMemory can't do.</summary>
public sealed class RefreshRotationTests : IAsyncLifetime
{
    private readonly FixedTime _time = new();
    private readonly IOptions<JwtOptions> _jwt = Options.Create(new JwtOptions
    {
        Issuer = "test",
        Audience = "test",
        AccessToken = new() { Key = new string('k', 32), ExpireMinutes = 5 },
        RefreshToken = new() { ExpireDays = 7 }
    });
    private DbContextOptions<ApplicationDbContext>? _options;

    private TokenService Tokens => new(_jwt, _time);

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable(PostgresFactAttribute.Variable);
        if (string.IsNullOrEmpty(server))
            return;

        var connection = new NpgsqlConnectionStringBuilder(server) { Database = $"linkup_test_{Guid.NewGuid():N}" };
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connection.ConnectionString, o => o.UseNetTopologySuite())
            .Options;

        await using var db = Db();
        await db.Database.MigrateAsync();
        db.Users.Add(TestDb.User("u1"));
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        if (_options is null)
            return;

        await using var db = Db();
        await db.Database.EnsureDeletedAsync();
    }

    private ApplicationDbContext Db() => new(_options!);

    private async Task<string> AddSessionAsync()
    {
        await using var db = Db();
        var token = Tokens.GenerateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = "u1",
            TokenHash = Tokens.HashRefreshToken(token),
            ExpiresAt = _time.Now.UtcDateTime.AddDays(7)
        });
        await db.SaveChangesAsync();
        return token;
    }

    private async Task<Result<TokenPair>> RefreshAsync(string token)
    {
        await using var db = Db();
        return await new RefreshTokenCommandHandler(
                Tokens, db, _jwt, _time, NullLogger<RefreshTokenCommandHandler>.Instance)
            .Handle(new RefreshTokenCommand(token), default);
    }

    private async Task<int> LiveSessionsAsync()
    {
        await using var db = Db();
        return await db.RefreshTokens.CountAsync(t => t.RevokedAt == null);
    }

    [PostgresFact]
    public async Task Handle_RotatesTheToken()
    {
        var old = await AddSessionAsync();

        var result = await RefreshAsync(old);

        Assert.NotEqual(old, result.Value.RefreshToken);
        Assert.Equal(1, await LiveSessionsAsync());
        Assert.True((await RefreshAsync(result.Value.RefreshToken)).IsSuccess);
    }

    [PostgresFact]
    public async Task ParallelRefreshes_AllSucceed_AndKeepOtherSessions()
    {
        await AddSessionAsync(); // another device

        for (var round = 1; round <= 20; round++)
        {
            var token = await AddSessionAsync();

            var results = await Task.WhenAll(
                Task.Run(() => RefreshAsync(token)), Task.Run(() => RefreshAsync(token)));

            Assert.All(results, r => Assert.True(r.IsSuccess));
            Assert.NotEqual(results[0].Value.RefreshToken, results[1].Value.RefreshToken);
            Assert.Equal(1 + 2 * round, await LiveSessionsAsync());
        }
    }

    [PostgresFact]
    public async Task ALostAnswer_CanBeAskedForAgain()
    {
        var old = await AddSessionAsync();
        await RefreshAsync(old); // the browser never got this answer
        _time.Now = _time.Now.AddSeconds(5);

        var retry = await RefreshAsync(old);

        Assert.True((await RefreshAsync(retry.Value.RefreshToken)).IsSuccess);
    }

    [PostgresFact]
    public async Task ARotatedToken_ReusedLate_EndsAllSessions()
    {
        await AddSessionAsync();
        var old = await AddSessionAsync();
        await RefreshAsync(old);
        _time.Now = _time.Now.AddSeconds(31);

        var result = await RefreshAsync(old);

        Assert.True(result.IsFailure);
        Assert.Equal(0, await LiveSessionsAsync());
    }

    [PostgresFact]
    public async Task ALoggedOutToken_Reused_EndsAllSessions()
    {
        await AddSessionAsync();
        var mine = await AddSessionAsync();
        await using (var db = Db())
            await new LogoutCommandHandler(db, Tokens, _time).Handle(new LogoutCommand(mine), default);

        await RefreshAsync(mine);

        Assert.Equal(0, await LiveSessionsAsync());
    }
}
