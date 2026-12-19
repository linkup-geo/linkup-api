using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Web.Infrastructure;

/// <summary>
/// The UI's own server calls the API for the browser. It proves itself with a shared secret, because a serverless
/// host has no fixed address to trust. Only then do we believe whom it is calling for; anyone else could invent
/// an address and get past the rate limit.
/// </summary>
public sealed class UiServer
{
    public const string SecretSetting = "UiServer:Secret";
    public const string SecretHeader = "X-LinkUp-Proxy-Secret";
    public const string ClientIpHeader = "X-LinkUp-Client-IP";
    private const int MinSecretLength = 32;

    private readonly byte[] _secretHash;
    private readonly Uri _clientUrl;

    public UiServer(string secret, string clientUrl)
    {
        if (secret.Length < MinSecretLength)
            throw new InvalidOperationException($"{SecretSetting} must have at least {MinSecretLength} characters.");

        _secretHash = Hash(secret);
        _clientUrl = new Uri(clientUrl);
    }

    public void Apply(HttpContext context)
    {
        var headers = context.Request.Headers;
        var isTrusted = CryptographicOperations.FixedTimeEquals(Hash(headers[SecretHeader].ToString()), _secretHash);
        var clientIp = headers[ClientIpHeader].ToString();
        headers.Remove(SecretHeader);
        headers.Remove(ClientIpHeader);
        if (!isTrusted)
            return;

        if (IPAddress.TryParse(clientIp, out var address))
            context.Connection.RemoteIpAddress = address;

        // The browser only knows the UI's address, so links made here (Google's callback) must point there.
        context.Request.Scheme = _clientUrl.Scheme;
        // Authority leaves out a default port; Google compares the address letter by letter.
        context.Request.Host = new HostString(_clientUrl.Authority);
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}

public static class UiServerExtensions
{
    /// <summary>Does nothing unless <see cref="UiServer.SecretSetting"/> is set.</summary>
    public static void UseUiServer(this WebApplication app)
    {
        if (app.Configuration[UiServer.SecretSetting] is not { Length: > 0 } secret)
            return;

        var uiServer = new UiServer(secret, app.Configuration["Client:Url"]!);
        app.Use((context, next) =>
        {
            uiServer.Apply(context);
            return next(context);
        });
    }
}
