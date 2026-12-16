using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Common.Results;
using Domain.Enums;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Application.Features.Auth;

public class RegisterCommand : IRequest<Result<TokenPair>>
{
    private string _email = string.Empty;
    public string Email
    {
        get => _email;
        set => _email = value?.Trim() ?? string.Empty;
    }
    public string DisplayName { get; set; } = null!;
    public string Password { get; set; } = null!;
}

public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.DisplayName)
            .NotEmpty().WithMessage("Please specify your name")
            .MinimumLength(2).WithMessage("Please enter a valid name")
            .MaximumLength(50).WithMessage("Please enter a valid name")
            .Must(name => name is null || name == name.Trim()).WithMessage("Please enter a valid name");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Please enter a valid email address");

        RuleFor(x => x.Password).NewPassword();
    }
}

public class RegisterCommandHandler(
    IIdentityService identity,
    ITokenService tokens,
    IApplicationDbContext db,
    IEmailQueue emails,
    IOptions<JwtOptions> jwt,
    IOptions<ClientOptions> client,
    TimeProvider time)
    : IRequestHandler<RegisterCommand, Result<TokenPair>>
{
    public async ValueTask<Result<TokenPair>> Handle(RegisterCommand request, CancellationToken ct)
    {
        var creation = await identity.CreateAsync(request.Email, request.DisplayName, request.Password);
        if (creation.IsFailure)
            return creation.Error!;

        var userId = creation.Value;
        var verificationToken = await identity.GenerateEmailConfirmationTokenAsync(userId);
        await VerificationTokens.SaveAsync(
            db, jwt.Value, time, userId, VerificationTokenType.EmailVerification, verificationToken, ct);

        emails.Enqueue(VerificationTokens.ConfirmationEmail(client.Value, request.Email, verificationToken,
            "Thank you for signing up. Please confirm your email address by clicking the button below.",
            "Verify email"));

        var refreshToken = RefreshTokens.Issue(db, tokens, jwt.Value, time, userId);
        await db.SaveChangesAsync(ct);

        var user = await db.UserViews.FirstAsync(u => u.Id == userId, ct);
        return new TokenPair { AccessToken = tokens.GenerateAccessToken(user), RefreshToken = refreshToken };
    }
}
