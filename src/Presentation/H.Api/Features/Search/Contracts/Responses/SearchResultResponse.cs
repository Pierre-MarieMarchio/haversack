namespace Haversack.Api.Features.Search.Contracts.Responses;

/// <summary>One document found.</summary>
/// <param name="Id">The document.</param>
/// <param name="Title">Its title, as written.</param>
/// <param name="LastChangedAt">Its last modification, or its creation when it was never modified.</param>
public sealed record SearchResultResponse(Guid Id, string Title, DateTimeOffset LastChangedAt);
