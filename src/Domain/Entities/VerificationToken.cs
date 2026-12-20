using Domain.Common;
using Domain.Enums;

namespace Domain.Entities;

public class VerificationToken : BaseToken
{
    public string Token { get; set; } = null!;
    public VerificationTokenType Type { get; set; }
    public string UserId { get; set; } = null!;
    public bool IsUsed { get; set; }
}