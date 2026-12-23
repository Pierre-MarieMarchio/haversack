namespace Haversack.Api.Features.Search.Contracts.Responses;

/// <summary>The documents of a space whose title holds the searched text.</summary>
/// <param name="Results">The first 20, in the order of their titles.</param>
/// <param name="TotalCount">How many documents match, those left out included.</param>
public sealed record SearchResponse(IReadOnlyList<SearchResultResponse> Results, int TotalCount);
