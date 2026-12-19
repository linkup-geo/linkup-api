using Application.Common.Models;

namespace Application.Common.Interfaces;

// Only the lookups the Auth use cases still need; they go away with the Auth slice.
public interface IUserService
{
    Task<Result<User>> GetUserByIdAsync(string id);
    Task<Result<User>> GetUserByEmailAsync(string email);
}
