using Infrastructure.Identity;

namespace Tests.Application.Common;

public class MapperTests
{
    [Fact]
    public void ApplicationUser_MapsIdentityFieldsAndVerification()
    {
        var user = new ApplicationUser
        {
            Id = "u1",
            UserName = "name",
            DisplayName = "Display",
            Email = "a@b.co",
            EmailConfirmed = true
        };

        var model = user.ToUser();

        Assert.Equal("u1", model.Id);
        Assert.Equal("Display", model.DisplayName);
        Assert.Equal("a@b.co", model.Email);
        Assert.True(model.EmailConfirmed);
    }
}
