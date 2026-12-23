namespace Haversack.Api.Features.Library.Contracts.Requests;

/// <summary>The paging and sorting of the documents of a folder, bound from the query string.</summary>
/// <param name="Paging"><c>offset</c>, the default; <c>cursor</c> is refused.</param>
/// <param name="Page">The page number.</param>
/// <param name="PageSize">The number of items per page.</param>
/// <param name="Cursor">Refused: this list has no cursor.</param>
/// <param name="Sort"><c>lastModifiedAt</c>, optionally suffixed <c>:asc</c> or <c>:desc</c>.</param>
public sealed record ListDocumentsRequest(
    string? Paging,
    int? Page,
    int? PageSize,
    string? Cursor,
    string? Sort);
