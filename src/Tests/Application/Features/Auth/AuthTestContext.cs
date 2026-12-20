using System.Buffers.Text;
using System.Text;
using Application.Common.Interfaces;
using Application.Common.Options;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using Moq;
using Tests.Application.Features.Users;

namespace Tests.Application.Features.Auth;

internal sealed class FixedTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Makes saving fail while an entity of the given type is waiting to be inserted.</summary>
internal sealed class FailingSave : SaveChangesInterceptor
{
    public Type? WhenAdding { get; set; }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
        eventData.Context!.ChangeTracker.Entries().Any(e => e.State == EntityState.Added && e.Entity.GetType() == WhenAdding)
            ? throw new DbUpdateException("save failed")
            : ValueTask.FromResult(result);
}

/// <summary>Real database (InMemory) and mocked ports, with one unconfirmed user "u1".</summary>
internal sealed class AuthTestContext
{
    public const string UserId = "u1";
    public const string Email = "u1@test.dev";

    public AuthTestContext()
    {
        Db = TestDb.Create(Save);
        var user = TestDb.User(UserId);
        user.EmailConfirmed = false;
        Db.Users.Add(user);
        Db.SaveChanges();

        var next = 0;
        Tokens.Setup(t => t.GenerateRefreshToken()).Returns(() => $"refresh-{++next}");
        Tokens.Setup(t => t.HashRefreshToken(It.IsAny<string>())).Returns((string s) => $"hash:{s}");
        Tokens.Setup(t => t.GenerateAccessToken(It.IsAny<global::Application.Common.Models.UserView>())).Returns("access-token");
        CurrentUser.Setup(c => c.Id).Returns(UserId);
    }

    public FailingSave Save { get; } = new();
    public ApplicationDbContext Db { get; }
    public FixedTime Time { get; } = new();
    public Mock<IIdentityService> Identity { get; } = new();
    public Mock<ITokenService> Tokens { get; } = new();
    public Mock<IEmailQueue> Emails { get; } = new();
    public Mock<ICurrentUser> CurrentUser { get; } = new();

    public IOptions<JwtOptions> Jwt { get; } = Options.Create(new JwtOptions
    {
        RefreshToken = new() { ExpireDays = 7 },
        VerificationToken = new() { ExpireMinutes = 60, CooldownSeconds = 60 }
    });

    public IOptions<ClientOptions> Client { get; } = Options.Create(new ClientOptions { Url = "https://app.test" });

    public DateTime UtcNow => Time.Now.UtcDateTime;

    public static string Encode(string token) => Base64Url.EncodeToString(Encoding.UTF8.GetBytes(token));

    public RefreshToken AddRefreshToken(string value, bool revoked = false, int expiresInDays = 7, string userId = UserId)
    {
        var token = new RefreshToken
        {
            UserId = userId,
            TokenHash = $"hash:{value}",
            CreatedAt = UtcNow,
            ExpiresAt = UtcNow.AddDays(expiresInDays)
        };
        if (revoked) token.Revoke(UtcNow);
        Db.RefreshTokens.Add(token);
        Db.SaveChanges();
        return token;
    }

    public VerificationToken AddVerificationToken(
        string value, VerificationTokenType type, bool used = false, int expiresInMinutes = 60, int createdSecondsAgo = 0)
    {
        var token = new VerificationToken
        {
            UserId = UserId,
            Token = value,
            Type = type,
            CreatedAt = UtcNow.AddSeconds(-createdSecondsAgo),
            ExpiresAt = UtcNow.AddMinutes(expiresInMinutes)
        };
        if (used) token.MarkUsed();
        Db.VerificationTokens.Add(token);
        Db.SaveChanges();
        return token;
    }
}
