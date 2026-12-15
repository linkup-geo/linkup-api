using System.ComponentModel.DataAnnotations;
namespace Application.Common.Options;

public class SmtpOptions
{
    public const string SectionName = "SmtpSettings";
    [Required] public string Server { get; set; } = string.Empty;
    [Range(1, 65535)] public int Port { get; set; }
    public string SenderName { get; set; } = string.Empty;
    [Required] public string SenderEmail { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool UseSsl { get; set; }
}