using Application.Common.DTOs;
using Application.Common.Options;
using Application.Common.Results;
using Application.Features.Auth;
using Infrastructure.Identity;
using Mediator;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Web.Infrastructure;

namespace Web.Endpoints;

public class Auth : EndpointGroupBase
{
    private const string GoogleCallbackName = "GoogleLoginCallback";

    public override void Map(WebApplication app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth");
        auth.MapGet("login/google", LoginWithGoogle).WithName(nameof(LoginWithGoogle));
        auth.MapPost("confirm-email", ConfirmEmail).WithName(nameof(ConfirmEmail));
        auth.MapPost("refresh-token", RefreshToken).WithName(nameof(RefreshToken));
        auth.MapPost("logout", Logout).WithName(nameof(Logout));
        auth.MapGet("callback/google", GoogleCallback).WithName(GoogleCallbackName);

        var limited = auth.MapGroup("").RequireRateLimiting(AuthRateLimit.Policy);
        limited.MapPost("login", Login).WithName(nameof(Login));
        limited.MapPost("register", Register).WithName(nameof(Register));
        limited.MapPost("forgot-password", ForgotPassword).WithName(nameof(ForgotPassword));
        limited.MapPost("reset-password", ResetPassword).WithName(nameof(ResetPassword));

        var authorized = auth.MapGroup("").RequireAuthorization();
        authorized.MapGet("verification-cooldown", GetCooldownRemainingSeconds).WithName(nameof(GetCooldownRemainingSeconds));
        authorized.MapGet("me", GetCurrentUserInfo).WithName(nameof(GetCurrentUserInfo));
        authorized.MapPost("resend-verification", ResendEmailVerification).WithName(nameof(ResendEmailVerification))
            .RequireRateLimiting(AuthRateLimit.Policy);
    }

    public IResult LoginWithGoogle(
        [FromQuery] string? returnUrl,
        LinkGenerator linkGenerator,
        SignInManager<ApplicationUser> signInManager,
        IOptions<ClientOptions> client,
        HttpContext context)
    {
        var callbackUrl = linkGenerator.GetUriByName(
            httpContext: context,
            endpointName: GoogleCallbackName,
            values: new { returnUrl = ReturnUrl.Sanitize(returnUrl, client.Value.Url) });

        var properties = signInManager.ConfigureExternalAuthenticationProperties("Google", callbackUrl);

        return Results.Challenge(properties, ["Google"]);
    }

    // Reachable directly, so the return URL is checked again here.
    public async Task<IResult> GoogleCallback(
        [FromQuery] string? returnUrl, HttpContext context, ISender sender,
        RefreshTokenCookie cookie, IOptions<ClientOptions> client, CancellationToken ct)
    {
        cookie.DeleteLegacy(context);
        var authResult = await context.AuthenticateAsync(GoogleDefaults.AuthenticationScheme);
        if (!authResult.Succeeded) return Results.Unauthorized();

        var result = await sender.Send(new LoginWithGoogleCommand(authResult.Principal), ct);
        if (result.IsSuccess)
            cookie.Write(context, result.Value);

        return Results.Redirect(ReturnUrl.Sanitize(returnUrl, client.Value.Url));
    }

    public async Task<IResult> Login(
        LoginCommand command, ISender sender, RefreshTokenCookie cookie, HttpContext context, CancellationToken ct)
    {
        cookie.DeleteLegacy(context);
        return SignedIn(await sender.Send(command, ct), cookie, context);
    }

    public async Task<IResult> Register(
        RegisterCommand command, ISender sender, RefreshTokenCookie cookie, HttpContext context, CancellationToken ct)
    {
        cookie.DeleteLegacy(context);
        return SignedIn(await sender.Send(command, ct), cookie, context);
    }

    public async Task<IResult> RefreshToken(
        ISender sender, RefreshTokenCookie cookie, HttpContext context, CancellationToken ct)
    {
        cookie.DeleteLegacy(context);
        var token = cookie.Read(context);
        if (string.IsNullOrEmpty(token))
            return Result.Failure(AuthErrors.InvalidRefreshToken).ToHttpResult();

        // A failure leaves the cookie alone: a parallel request may just have set a good one.
        return SignedIn(await sender.Send(new RefreshTokenCommand(token), ct), cookie, context);
    }

    public async Task<IResult> Logout(
        ISender sender, RefreshTokenCookie cookie, HttpContext context, CancellationToken ct)
    {
        var token = cookie.Read(context);
        cookie.Delete(context);
        cookie.DeleteLegacy(context);

        return string.IsNullOrEmpty(token)
            ? Results.NoContent()
            : (await sender.Send(new LogoutCommand(token), ct)).ToHttpResult();
    }

    public async Task<IResult> ForgotPassword(ForgotPasswordCommand command, ISender sender, CancellationToken ct) =>
        (await sender.Send(command, ct)).ToHttpResult(StatusCodes.Status200OK);

    public async Task<IResult> ResetPassword(ResetPasswordCommand command, ISender sender, CancellationToken ct) =>
        (await sender.Send(command, ct)).ToHttpResult(StatusCodes.Status200OK);

    public async Task<IResult> ConfirmEmail(ConfirmEmailCommand command, ISender sender, CancellationToken ct) =>
        (await sender.Send(command, ct)).ToHttpResult(StatusCodes.Status200OK);

    public async Task<IResult> ResendEmailVerification(ISender sender, CancellationToken ct) =>
        (await sender.Send(new ResendEmailVerificationCommand(), ct)).ToHttpResult(StatusCodes.Status200OK);

    public async Task<IResult> GetCooldownRemainingSeconds(ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetEmailVerificationCooldownQuery(), ct)).ToHttpResult();

    public async Task<IResult> GetCurrentUserInfo(ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetCurrentUserInfoQuery(), ct)).ToHttpResult();

    /// <summary>The refresh token goes into the cookie, the access token into the body.</summary>
    private static IResult SignedIn(Result<TokenPair> result, RefreshTokenCookie cookie, HttpContext context)
    {
        if (result.IsFailure)
            return result.ToHttpResult();

        cookie.Write(context, result.Value.RefreshToken);
        return Results.Ok(result.Value.AccessToken);
    }
}
