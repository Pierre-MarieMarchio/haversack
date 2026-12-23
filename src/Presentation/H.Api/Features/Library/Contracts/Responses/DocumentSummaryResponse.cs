namespace Haversack.Api.Features.Library.Contracts.Responses;

/// <summary>One document in the list of a folder.</summary>
public sealed record DocumentSummaryResponse(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastModifiedAt);
