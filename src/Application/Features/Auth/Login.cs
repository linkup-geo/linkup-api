using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Common.Results;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Application.Features.Auth;

public class LoginCommand : IRequest<Result<TokenPair>>
{
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
}

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Please enter a valid email address")
            .Must(email => email is null || email == email.Trim()).WithMessage("Please enter a valid email address");

        // Complexity is a rule for new passwords; here it would only reveal it and lock out older accounts.
        RuleFor(x => x.Password).NotEmpty().WithMessage("Password is required");
    }
}

public class LoginCommandHandler(
    IIdentityService identity,
    ITokenService tokens,
    IApplicationDbContext db,
    IOptions<JwtOptions> jwt,
    TimeProvider time)
    : IRequestHandler<LoginCommand, Result<TokenPair>>
{
    public async ValueTask<Result<TokenPair>> Handle(LoginCommand request, CancellationToken ct)
    {
        var login = await identity.CheckPasswordAsync(request.Email, request.Password);
        if (login.IsFailure)
            return login.Error!;

        var user = await db.UserViews.FirstAsync(u => u.Id == login.Value, ct);
        var refreshToken = RefreshTokens.Issue(db, tokens, jwt.Value, time, user.Id);
        await db.SaveChangesAsync(ct);

        return new TokenPair { AccessToken = tokens.GenerateAccessToken(user), RefreshToken = refreshToken };
    }
}
