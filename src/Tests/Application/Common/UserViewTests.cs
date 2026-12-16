using Infrastructure.Identity;
using Tests.Application.Features.Users;

namespace Tests.Application.Common;

public class UserViewTests
{
    [Fact]
    public void ApplicationUser_MapsIdentityFieldsAndVerification()
    {
        using var db = TestDb.Create();
        db.Users.Add(new ApplicationUser
        {
            Id = "u1",
            UserName = "name",
            DisplayName = "Display",
            Email = "a@b.co",
            EmailConfirmed = true
        });
        db.SaveChanges();

        var view = db.UserViews.Single();

        Assert.Equal("u1", view.Id);
        Assert.Equal("Display", view.DisplayName);
        Assert.Equal("a@b.co", view.Email);
        Assert.True(view.EmailConfirmed);
    }
}
