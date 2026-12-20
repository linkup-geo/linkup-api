namespace Application.Common.Interfaces;

/// <summary>An email with one call-to-action button.</summary>
public sealed record EmailMessage(
    string To,
    string Subject,
    string Title,
    string Message,
    string ActionUrl,
    string ActionText,
    string FooterNote = "If you did not request this action, you can safely ignore this email.");

public interface IEmailQueue
{
    /// <summary>Hands the email to a background sender. Never blocks and never fails the request.</summary>
    void Enqueue(EmailMessage message);
}
