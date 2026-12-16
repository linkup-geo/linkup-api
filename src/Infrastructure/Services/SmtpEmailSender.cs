using System.Net;
using Application.Common.Interfaces;
using Application.Common.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Infrastructure.Services;

public interface IEmailSender
{
    Task SendAsync(EmailMessage email, CancellationToken ct);
}

public sealed class SmtpEmailSender(IOptions<SmtpOptions> options, TimeProvider time) : IEmailSender
{
    private readonly SmtpOptions _settings = options.Value;

    public async Task SendAsync(EmailMessage email, CancellationToken ct)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
        message.To.Add(MailboxAddress.Parse(email.To));
        message.Subject = email.Subject;
        message.Body = new TextPart("html") { Text = Render(email) };

        using var client = new SmtpClient();
        await client.ConnectAsync(
            _settings.Server,
            _settings.Port,
            _settings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto,
            ct);
        await client.AuthenticateAsync(_settings.Username, _settings.Password, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }

    private string Render(EmailMessage email)
    {
        var (title, text, url, action, footer) = (
            WebUtility.HtmlEncode(email.Title),
            WebUtility.HtmlEncode(email.Message),
            WebUtility.HtmlEncode(email.ActionUrl),
            WebUtility.HtmlEncode(email.ActionText),
            WebUtility.HtmlEncode(email.FooterNote));

        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="UTF-8" />
                <meta name="viewport" content="width=device-width, initial-scale=1.0" />
                <title>{title}</title>
            </head>
            <body style="margin:0; padding:0; background-color:#f6f7f9; font-family:Arial, sans-serif;">
                <table width="100%" cellpadding="0" cellspacing="0">
                    <tr>
                        <td align="center" style="padding:40px 20px;">
                            <table width="100%" style="max-width:600px; background:#ffffff; border-radius:8px; padding:32px;">
                                <tr><td style="font-size:22px; font-weight:bold; color:#333; padding-bottom:16px;">{title}</td></tr>
                                <tr><td style="font-size:16px; color:#555; line-height:1.6; padding-bottom:24px;">{text}</td></tr>
                                <tr>
                                    <td align="center" style="padding-bottom:32px;">
                                        <a href="{url}" style="display:inline-block; padding:14px 28px; background-color:#2E7D32; color:#ffffff; text-decoration:none; border-radius:6px; font-weight:bold;">{action}</a>
                                    </td>
                                </tr>
                                <tr><td style="font-size:14px; color:#888; line-height:1.5;">{footer}</td></tr>
                            </table>
                            <div style="font-size:12px; color:#aaa; margin-top:16px;">© {time.GetUtcNow().Year}</div>
                        </td>
                    </tr>
                </table>
            </body>
            </html>
            """;
    }
}
