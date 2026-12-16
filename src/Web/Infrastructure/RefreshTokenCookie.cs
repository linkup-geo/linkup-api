using Application.Common.Options;
using Microsoft.Extensions.Options;

namespace Web.Infrastructure;

public sealed class RefreshTokenCookie(IOptions<JwtOptions> jwt, TimeProvider time)
{
    // Not the pre-refactor "refreshToken": that cookie has Path=/ and, where both exist, would shadow this one.
    private const string Name = "linkup_refresh";

    public string? Read(HttpContext context) => context.Request.Cookies[Name];

    public void Write(HttpContext context, string token)
    {
        var options = Options();
        options.Expires = time.GetUtcNow().AddDays(jwt.Value.RefreshToken.ExpireDays);
        context.Response.Cookies.Append(Name, token, options);
    }

    public void Delete(HttpContext context) => context.Response.Cookies.Delete(Name, Options());

    // TODO(remove after 2027-03): clears the pre-refactor cookie, which nothing reads any more.
    public void DeleteLegacy(HttpContext context)
    {
        var options = Options();
        options.Path = "/";
        context.Response.Cookies.Delete("refreshToken", options);
    }

    private static CookieOptions Options() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.None,
        Path = "/api/auth"
    };
}
