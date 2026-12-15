using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Application.Common.Options;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required, ValidateObjectMembers] public AccessTokenOptions AccessToken { get; set; } = null!;
    [Required, ValidateObjectMembers] public RefreshTokenOptions RefreshToken { get; set; } = null!;
    [Required, ValidateObjectMembers] public VerificationTokenOptions VerificationToken { get; set; } = null!;
    [Required] public string Issuer { get; set; } = null!;
    [Required] public string Audience { get; set; } = null!;

    public class AccessTokenOptions
    {
        [Required, MinLength(32)] public string Key { get; set; } = null!;
        [Range(1, int.MaxValue)] public int ExpireMinutes { get; set; }
    }

    public class RefreshTokenOptions
    {
        [Required] public string Key { get; set; } = null!;
        [Range(1, int.MaxValue)] public int ExpireDays { get; set; }
    }

    public class VerificationTokenOptions
    {
        [Required] public string Key { get; set; } = null!;
        [Range(1, int.MaxValue)] public int ExpireMinutes { get; set; }
        [Range(0, int.MaxValue)] public int CooldownSeconds { get; set; }
    }
}
