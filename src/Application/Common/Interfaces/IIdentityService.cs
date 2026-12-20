using Application.Common.Results;

namespace Application.Common.Interfaces;

public sealed record ExternalSignIn(string UserId, bool TookOverUnconfirmedAccount);

/// <summary>Accounts and credentials. UserManager takes no cancellation token, so neither does this port.</summary>
public interface IIdentityService
{
    Task<string?> FindIdByEmailAsync(string email);

    /// <summary>Returns the id of the new, unconfirmed account.</summary>
    Task<Result<string>> CreateAsync(string email, string displayName, string password);

    Task<Result<string>> CheckPasswordAsync(string email, string password);

    Task<string> GenerateEmailConfirmationTokenAsync(string userId);
    Task<string> GeneratePasswordResetTokenAsync(string userId);
    Task<Result> ConfirmEmailAsync(string userId, string token);
    Task<Result> ResetPasswordAsync(string userId, string token, string newPassword);

    /// <summary>
    /// Finds, links or creates the account behind an external login. An unconfirmed local account loses its
    /// password before it is linked, because whoever registered it never proved they own the address.
    /// </summary>
    Task<Result<ExternalSignIn>> SignInExternalAsync(string provider, string providerKey, string email, string displayName);
}
