using Application.Common.Interfaces;
using Application.Common.Paging;
using Application.Common.Results;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Users;

/// <summary>Cursor is the integer offset of the first item, as a string.</summary>
public sealed record SearchUsersQuery(string DisplayName, string? Cursor, int PageSize)
    : IRequest<Result<CursorPage<SearchedUserDto>>>;

public sealed record SearchedUserDto(string Id, string DisplayName, bool IsFollowed);

public sealed class SearchUsersValidator : AbstractValidator<SearchUsersQuery>
{
    public SearchUsersValidator()
    {
        RuleFor(x => x.DisplayName).NotNull();
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
        RuleFor(x => x.Cursor)
            .Must(c => int.TryParse(c, out var offset) && offset >= 0)
            .When(x => !string.IsNullOrEmpty(x.Cursor))
            .WithMessage("Cursor is not valid");
    }
}

public sealed class SearchUsersHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<SearchUsersQuery, Result<CursorPage<SearchedUserDto>>>
{
    public async ValueTask<Result<CursorPage<SearchedUserDto>>> Handle(SearchUsersQuery request, CancellationToken ct)
    {
        var currentUserId = currentUser.Id;
        var offset = string.IsNullOrEmpty(request.Cursor) ? 0 : int.Parse(request.Cursor);
        var pattern = $"%{EscapeLikePattern(request.DisplayName)}%";

        var items = await db.UserViews
            .Where(u => EF.Functions.ILike(u.DisplayName, pattern, "\\"))
            .OrderByDescending(u => db.UserFollows.Count(f => f.FolloweeId == u.Id))
            .ThenBy(u => u.Id)
            .Skip(offset)
            .Take(request.PageSize)
            .Select(u => new SearchedUserDto(
                u.Id,
                u.DisplayName,
                currentUserId != null && db.UserFollows.Any(f => f.FollowerId == currentUserId && f.FolloweeId == u.Id)))
            .ToListAsync(ct);

        var nextCursor = items.Count < request.PageSize ? null : (offset + request.PageSize).ToString();
        return new CursorPage<SearchedUserDto>(items, nextCursor);
    }

    /// <summary>Makes <c>\</c>, <c>%</c> and <c>_</c> in user input match literally in an ILIKE pattern.</summary>
    public static string EscapeLikePattern(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
