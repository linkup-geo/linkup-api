using Application.Common.Results;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Tests.Infrastructure.Identity;

/// <summary>The real UserManager over the InMemory provider.</summary>
public sealed class IdentityServiceTests : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IdentityService _identity;

    public IdentityServiceTests()
    {
        var database = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(database));
        services.AddIdentityCore<ApplicationUser>(o => o.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<ApplicationDbContext>();

        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateScope();
        _users = _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        _identity = new IdentityService(_users);
    }

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task SignInExternal_RemovesThePassword_OnlyFromAnUnconfirmedAccount(bool confirmed, bool tookOver)
    {
        var id = (await _identity.CreateAsync("a@b.co", "Someone", "Password123!")).Value;
        var user = (await _users.FindByIdAsync(id))!;
        user.EmailConfirmed = confirmed;
        await _users.UpdateAsync(user);

        var result = await _identity.SignInExternalAsync("Google", "key", "a@b.co", "Owner");

        Assert.Equal(id, result.Value.UserId);
        Assert.Equal(tookOver, result.Value.TookOverUnconfirmedAccount);
        Assert.Equal(confirmed, await _users.HasPasswordAsync(user));
        Assert.True(user.EmailConfirmed);
        Assert.Equal(id, (await _users.FindByLoginAsync("Google", "key"))!.Id);
    }

    [Fact]
    public async Task SignInExternal_CreatesAConfirmedAccount_ThenFindsItByLogin()
    {
        var first = await _identity.SignInExternalAsync("Google", "key", "new@b.co", "New");
        var second = await _identity.SignInExternalAsync("Google", "key", "new@b.co", "New");

        Assert.Equal(first.Value.UserId, second.Value.UserId);
        Assert.True((await _users.FindByIdAsync(first.Value.UserId))!.EmailConfirmed);
    }

    [Fact]
    public async Task CheckPassword_AndDuplicateEmail_ReportTheRightErrors()
    {
        var id = (await _identity.CreateAsync("a@b.co", "Someone", "Password123!")).Value;

        Assert.Equal(id, (await _identity.CheckPasswordAsync("a@b.co", "Password123!")).Value);
        Assert.Equal(ErrorType.Unauthorized, (await _identity.CheckPasswordAsync("a@b.co", "wrong")).Error!.Type);
        Assert.Equal(ErrorType.Unauthorized, (await _identity.CheckPasswordAsync("no@b.co", "wrong")).Error!.Type);
        Assert.Equal(ErrorType.Conflict, (await _identity.CreateAsync("a@b.co", "Other", "Password123!")).Error!.Type);
    }
}
