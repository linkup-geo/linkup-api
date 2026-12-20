namespace Application.Features.Auth;

public static class ReturnUrl
{
    /// <summary>
    /// The URL to send the browser back to after an external login: <paramref name="returnUrl"/> only when it
    /// has the same origin as the client app, otherwise the client app itself.
    /// </summary>
    public static string Sanitize(string? returnUrl, string clientUrl) =>
        Uri.TryCreate(returnUrl, UriKind.Absolute, out var target)
        && Uri.TryCreate(clientUrl, UriKind.Absolute, out var client)
        && Uri.Compare(target, client, UriComponents.SchemeAndServer, UriFormat.Unescaped,
            StringComparison.OrdinalIgnoreCase) == 0
            ? target.AbsoluteUri
            : clientUrl;
}
