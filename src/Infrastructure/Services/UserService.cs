using Application.Common;
using Application.Common.Interfaces;
using Application.Common.Models;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Services;

// Only the lookups the Auth use cases still need; they go away with the Auth slice.
public class UserService(UserManager<ApplicationUser> userManager) : IUserService
{
    public async Task<Result<User>> GetUserByIdAsync(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        return user == null ? Result<User>.Failure("User not found", 404) : Result<User>.Success(user.ToUser());
    }

    public async Task<Result<User>> GetUserByEmailAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user == null ? Result<User>.Failure("User not found", 404) : Result<User>.Success(user.ToUser());
    }
}
