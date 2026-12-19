namespace Application.Common.Models;

/// <summary>
/// Read-only projection of an account, so handlers can join posts, comments and follows to their authors
/// in a single query without depending on the Identity types of the Infrastructure layer.
/// </summary>
/// <remarks>
/// Properties rather than a constructor: EF Core can only filter and order on the members of a projection
/// that is built with a member initializer.
/// </remarks>
public sealed class UserView
{
    public required string Id { get; init; }
    public required string DisplayName { get; init; }
    public required string Email { get; init; }
    public required bool EmailConfirmed { get; init; }
}
