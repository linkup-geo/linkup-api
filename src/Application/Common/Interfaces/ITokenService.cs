using Application.Common.Models;

namespace Application.Common.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(UserView user);

    /// <summary>A new random refresh token, as sent to the client. Only its hash is stored.</summary>
    string GenerateRefreshToken();

    string HashRefreshToken(string refreshToken);
}
