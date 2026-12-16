using Application.Common.Results;

namespace Application.Features.Auth;

public static class AuthErrors
{
    public static readonly Error Unauthorized = Error.Unauthorized("Auth.Unauthorized", "You need to log in");
    public static readonly Error InvalidRefreshToken = Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid or expired token");
    public static readonly Error ConfirmEmailFailed = Error.Validation("Auth.ConfirmEmailFailed", "Failed to verify email");
    public static readonly Error ResetPasswordFailed = Error.Validation("Auth.ResetPasswordFailed", "Failed to reset password");
    public static readonly Error TokenUsed = Error.Validation("Auth.TokenUsed", "Token is already used");
    public static readonly Error TokenExpired = Error.Validation("Auth.TokenExpired", "Token has expired");
    public static readonly Error EmailAlreadyConfirmed = Error.Conflict("Auth.EmailAlreadyConfirmed", "Email is already confirmed");

    public static Error Cooldown(int seconds) =>
        Error.TooManyRequests("Auth.EmailCooldown", $"Please wait {seconds} seconds before requesting another email.");
}
