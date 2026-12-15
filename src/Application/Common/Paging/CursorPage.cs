namespace Application.Common.Paging;

/// <summary>One page of a cursor-paged list. <see cref="NextCursor"/> is null on the last page.</summary>
public sealed record CursorPage<T>(List<T> Items, string? NextCursor);
