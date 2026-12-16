using FluentValidation;

namespace Application.Features.Auth;

internal static class PasswordRules
{
    public static IRuleBuilderOptions<T, string> NewPassword<T>(this IRuleBuilder<T, string> rule) => rule
        .NotEmpty()
        .WithMessage("Password is required")
        .MinimumLength(8)
        .WithMessage("Password must be at least 8 characters long")
        .Matches(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$")
        .WithMessage("Password must have at least one uppercase letter, one lowercase letter and one number");
}
