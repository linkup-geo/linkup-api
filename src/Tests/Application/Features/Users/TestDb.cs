using Infrastructure.Identity;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Tests.Application.Features.Users;

/// <summary>An <see cref="ApplicationDbContext"/> on the InMemory provider: no spatial queries, ILike or raw SQL.</summary>
internal static class TestDb
{
    public static ApplicationDbContext Create(params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptors)
            .Options);

    public static ApplicationUser User(string id, string displayName = "") => new()
    {
        Id = id,
        UserName = id,
        DisplayName = string.IsNullOrEmpty(displayName) ? id : displayName,
        Email = $"{id}@test.dev",
        EmailConfirmed = true
    };
}
