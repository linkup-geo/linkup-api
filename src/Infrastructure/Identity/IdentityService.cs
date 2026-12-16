using Application.Common.Interfaces;
using Application.Common.Results;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity;

public sealed class IdentityService(UserManager<ApplicationUser> userManager) : IIdentityService
{
    private static readonly Error InvalidCredentials =
        Error.Unauthorized("Auth.InvalidCredentials", "Invalid email or password");

    public async Task<string?> FindIdByEmailAsync(string email) => (await userManager.FindByEmailAsync(email))?.Id;

    public async Task<Result<string>> CreateAsync(string email, string displayName, string password)
    {
        if (await userManager.FindByEmailAsync(email) is not null)
            return Error.Conflict("Auth.EmailTaken", "User with this email already exists");

        var user = new ApplicationUser { DisplayName = displayName, UserName = email, Email = email };
        var result = await userManager.CreateAsync(user, password);

        return result.Succeeded ? user.Id : Error.Validation("Auth.CreateFailed", "Failed to create user");
    }

    public async Task<Result<string>> CheckPasswordAsync(string email, string password)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
            return InvalidCredentials;

        if (!await userManager.HasPasswordAsync(user))
            return Error.Validation("Auth.ExternalAccount", "This account was created with Google. Please login with Google.");

        return await userManager.CheckPasswordAsync(user, password) ? user.Id : InvalidCredentials;
    }

    public async Task<string> GenerateEmailConfirmationTokenAsync(string userId) =>
        await userManager.GenerateEmailConfirmationTokenAsync(await GetAsync(userId));

    public async Task<string> GeneratePasswordResetTokenAsync(string userId) =>
        await userManager.GeneratePasswordResetTokenAsync(await GetAsync(userId));

    public async Task<Result> ConfirmEmailAsync(string userId, string token) =>
        ToResult(await userManager.ConfirmEmailAsync(await GetAsync(userId), token), "Auth.ConfirmEmailFailed");

    public async Task<Result> ResetPasswordAsync(string userId, string token, string newPassword) =>
        ToResult(await userManager.ResetPasswordAsync(await GetAsync(userId), token, newPassword), "Auth.ResetPasswordFailed");

    public async Task<Result<ExternalSignIn>> SignInExternalAsync(
        string provider, string providerKey, string email, string displayName)
    {
        var linked = await userManager.FindByLoginAsync(provider, providerKey);
        if (linked is not null)
            return new ExternalSignIn(linked.Id, false);

        var tookOver = false;
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, DisplayName = displayName, EmailConfirmed = true };
            ThrowIfFailed(await userManager.CreateAsync(user), "create user");
        }
        else if (!user.EmailConfirmed)
        {
            // Failing here must stop the login: linking would leave the stranger's password working.
            if (await userManager.HasPasswordAsync(user))
                ThrowIfFailed(await userManager.RemovePasswordAsync(user), "remove password");

            user.EmailConfirmed = true;
            ThrowIfFailed(await userManager.UpdateAsync(user), "confirm email");
            tookOver = true;
        }

        var added = await userManager.AddLoginAsync(user, new UserLoginInfo(provider, providerKey, provider));
        if (!added.Succeeded && added.Errors.Any(e => e.Code != "LoginAlreadyAssociated"))
            return Error.Failure("Auth.ExternalLoginFailed", "Unable to add the external login");

        return new ExternalSignIn(user.Id, tookOver);
    }

    private async Task<ApplicationUser> GetAsync(string userId) =>
        await userManager.FindByIdAsync(userId)
        ?? throw new InvalidOperationException($"User {userId} does not exist.");

    private static Result ToResult(IdentityResult result, string code) =>
        result.Succeeded
            ? Result.Success()
            : Error.Validation(code, string.Join(", ", result.Errors.Select(e => e.Description)));

    private static void ThrowIfFailed(IdentityResult result, string action)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Unable to {action}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
    }
}
