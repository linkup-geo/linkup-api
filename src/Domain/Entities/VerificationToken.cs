using Domain.Common;
using Domain.Enums;

namespace Domain.Entities;

public class VerificationToken : BaseToken
{
    public string Token { get; init; } = null!;
    public VerificationTokenType Type { get; init; }
    public string UserId { get; init; } = null!;
    public bool IsUsed { get; private set; }

    /// <summary>A token works once, so this can't be undone.</summary>
    public void MarkUsed() => IsUsed = true;
}